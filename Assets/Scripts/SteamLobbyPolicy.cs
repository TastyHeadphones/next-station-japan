using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using Steamworks;

namespace Shiosai
{
    // The passenger profile, block list and chat consent are loaded once.
    // Steam connectivity can recover, but an account change requires a relaunch.
    public sealed class SteamAccountGate
    {
        readonly (ulong user,uint app) profile;
        readonly Func<(ulong user,uint app)> current;
        public bool Lost {get;private set;}

        public SteamAccountGate(ulong user,uint app,Func<(ulong user,uint app)> current)
        {
            profile=(user,app);
            this.current=current;
            Lost=user==0;
        }

        public bool Check()
        {
            if(Lost)return false;
            try {Lost=current()!=profile;}
            catch(InvalidOperationException){Lost=true;} // Steam client interface gone.
            return !Lost;
        }

        public bool Dispatch(System.Action callbacks)
        {
            if(!Check())return false;
            callbacks();
            return Check();
        }
    }

    // The launch mode belongs to this process. Lobby metadata, invitations
    // and retries can select a destination but never change the launch mode.
    public readonly struct RideScope
    {
        public static RideScope Current=>new(SampleTrip.Current);
        readonly SampleTrip.Mode mode;
        public RideScope(SampleTrip.Mode mode)=>this.mode=mode;
        public bool Standard=>mode==SampleTrip.Mode.Standard;
        public bool CanJoin(bool? invitation)=>Standard || mode==SampleTrip.Mode.Together && invitation==true;
        // A previous lab host may send Welcome without checking LocalRideHello.
        // Reserve the high bit for the pair's four-line route table both ways.
        public ushort Protocol=>mode==SampleTrip.Mode.Together?
            (ushort)(RailClock.Protocol | 0x8000):RailClock.Protocol;
        public bool MatchesLocal(bool tokyo,ushort protocol)=>CanJoin(tokyo) && protocol==Protocol;
        public string Build(string version)=>SteamLobbyPolicy.Build(
            mode==SampleTrip.Mode.Together?"otemachi-pair-"+version:version,Protocol);

        // Keep blocks and chat consent with the same Steam account across
        // both samples and the normal playtest. Isolate all journal slots.
        public string ProfileKey(string key)
        {
            if(Standard || key is "Blocks1" or "TextChat")return key;
            return (mode==SampleTrip.Mode.Alone?"OtemachiSolo.":"OtemachiPair.")+key;
        }
    }

    // The room key excludes other games on the development App ID. The build
    // and wire version must match even when the lobby came from an invitation.
    public static class SteamLobbyPolicy
    {
        public const string Tag="next-station-japan";
        public static int Capacity=>SampleTrip.Capacity;
        public static string Mode(bool tokyo)=>tokyo?"tokyo-1980":"shiosai";
        public static string Build(string version,ushort protocol)=>
            version+"-"+protocol.ToString(CultureInfo.InvariantCulture);

        // Steam URL launches can supply parameters separately from the OS
        // process arguments. Accept only the lobby invitation, never flags.
        public static ulong LaunchLobby(string command)
        {
            if(string.IsNullOrWhiteSpace(command) || command.Length>256)return 0;
            var parts=command.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
            return parts.Length==2?ProcessLobby(parts):0;
        }

        // The process may also have unrelated game flags. Never guess which
        // lobby was intended when multiple destinations were supplied.
        public static ulong ProcessLobby(string[] args)
        {
            if(args==null)return 0;
            int i=Array.IndexOf(args,"+connect_lobby");
            return i>=0 && i+1<args.Length && i==Array.LastIndexOf(args,"+connect_lobby") &&
                ulong.TryParse(args[i+1],NumberStyles.None,CultureInfo.InvariantCulture,out ulong target)?target:0;
        }

        // Steam can report a full lobby before membership. Cached metadata
        // can label an invitation, but never authorizes the passenger.
        public static bool? InviteMode(string game,string build,string expected,string mode)
        {
            if(game!=Tag || string.IsNullOrEmpty(expected) || build!=expected)return null;
            if(!RideScope.Current.CanJoin(mode==Mode(true)))return null;
            if(mode==Mode(true))return true;
            if(mode==Mode(false))return false;
            return null;
        }

        public static bool Compatible(string game,string build,string expected,string mode,
                                      int limit,int count,out bool tokyo)
        {
            var destination=InviteMode(game,build,expected,mode);
            tokyo=destination==true;
            return destination.HasValue && limit==Capacity && count>=1 && count<=limit;
        }

        // Never disclose whether a refusal involved another passenger's block.
        public static string JoinFailure(uint response,bool failed)
        {
            if(failed)return "unavailable";
            return (EChatRoomEnterResponse)response switch {
                EChatRoomEnterResponse.k_EChatRoomEnterResponseFull=>"roomFull",
                EChatRoomEnterResponse.k_EChatRoomEnterResponseDoesntExist=>"rideClosed",
                _=>"unavailable"
            };
        }

        public static string PassengerName(string raw)
        {
            string name=RideSession.Clean(raw);
            if(name.Length==0 || name=="[unknown]")return "Passenger";
            return name.Length>24?name.Substring(0,24):name;
        }

        // Steam can supply the first display name after the reliable
        // introduction. A connection ID can be reused after a handoff.
        public static bool RefreshPersona(ref Introduction passenger,PersonaStateChange_t change,
            Func<CSteamID,string> lookup,Func<string,ulong,bool,string> filter)
        {
            const EPersonaChange nameFlags=EPersonaChange.k_EPersonaChangeName |
                EPersonaChange.k_EPersonaChangeNameFirstSet;
            ulong user=change.m_ulSteamID;
            if(user==0 || passenger.user!=user || (change.m_nChangeFlags & nameFlags)==0)return false;
            return ResolveName(ref passenger,lookup,filter);
        }

        internal static bool ResolveName(ref Introduction passenger,Func<CSteamID,string> lookup,
            Func<string,ulong,bool,string> filter)
        {
            ulong user=passenger.user;
            if(user==0)return false;
            string name=lookup(new CSteamID(user));
            if(string.IsNullOrWhiteSpace(name) || name=="[unknown]")return false;
            passenger.name=PassengerName(filter(PassengerName(name),user,true));
            return true;
        }

        public static bool ReleaseAppMatches(byte[] configured,uint active)
        {
            if(active==0 || active==480 || configured==null || configured.Length>10)return false;
            string expected=active.ToString(CultureInfo.InvariantCulture);
            if(expected.Length!=configured.Length)return false;
            for(int i=0;i<configured.Length;i++)if(configured[i]!=expected[i])return false;
            return true;
        }

        public static string Redact(string value)=>
            string.IsNullOrEmpty(value)?value:Regex.Replace(value,@"[0-9]{15,}","[Steam]");

        public static bool ValidClock(double time,double epoch,int weather,int hour,int season) =>
            double.IsFinite(time) && time>=0 && time<=31536000 &&
            double.IsFinite(epoch) && Math.Abs(epoch)<=31536000 &&
            weather>=0 && weather<4 && hour>=0 && hour<4 && season>=0 && season<4;
    }

    // Steam may not expose roster size to a non-member. A public owner
    // advertises only the number of occupied lobby slots, never identities.
    // This hint cannot authorize entry or replace the post-join roster.
    public sealed class SteamPublicCount
    {
        public const string Key="nsj-riders";
        int published;
        public bool Active {get;private set;}

        public static int Read(bool publicSearch,int direct,string hint)
        {
            // Preserve even an invalid or full live result for the normal
            // capacity check. Only zero means that no count was supplied.
            if(!publicSearch || SampleTrip.Active || direct!=0)return direct;
            if(string.IsNullOrEmpty(hint) || hint.Length>2 || hint[0]=='0')return 0;
            int count=0;
            foreach(char digit in hint)
            {
                if(digit<'0' || digit>'9')return 0;
                count=count*10+digit-'0';
            }
            return count<=SteamLobbyPolicy.Capacity?count:0;
        }

        public void Begin(bool recovering,bool privateRide,string inherited)
        {
            // A successor's own last hosting preference is unrelated to the
            // room they inherited. Only continue an existing public tally.
            Active=!SampleTrip.Active && (recovering?Read(true,0,inherited)>0:!privateRide);
            published=0;
        }

        public bool Update(int count,Func<string,bool> write)
        {
            if(!Active)return true;
            if(count<1 || count>SteamLobbyPolicy.Capacity)return false;
            if(count==published)return true;
            if(!write(count.ToString(CultureInfo.InvariantCulture)))return false;
            published=count;
            return true;
        }
    }

    // The gamepad samples A before Steam callbacks run. In the offline lobby
    // the Browse and Accept buttons overlap. A mouse press can also span a
    // new card, a late sender or a dismissal. Require a repaint before use.
    public sealed class SteamInviteInput
    {
        (ulong lobby,ulong sender,bool? world,bool switching,bool checking) painted;
        int lastFrame;
        bool changed;

        public void Dismiss()
        {
            if(painted.lobby!=0)changed=true;
            painted=default;
        }

        public bool Observe(ulong lobby,ulong sender,bool? world,bool switching,bool checking,
            int frame,bool repaint,bool held)
        {
            var current=lobby==0?default:(lobby,sender,world,switching,checking);
            bool same=!changed && current==painted &&
                (lobby==0 || lastFrame==frame || unchecked(lastFrame+1)==frame);
            if(repaint)
            {
                // A press begun on another control cannot be rearmed by
                // repainting its replacement while the button is held.
                changed=held && !same;
                painted=current;
                lastFrame=frame;
            }
            return same;
        }
    }

    // Launch parameters do not authenticate a sender. A request in flight
    // must not replace the current screen, cancel a search or join a lobby.
    public sealed class SteamInvitePreview
    {
        readonly SteamInviteCheck check=new();
        public bool Pending=>check.Pending;
        public ulong Target=>check.Target;
        public ulong Sender {get;private set;}
        const double DuplicateWindow=2;
        readonly (ulong lobby,double until)[] ignoredRooms=new (ulong,double)[16];
        double nextLaunch;
        string notice;
        double noticeUntil;

        // A URL and the matching overlay callback can cross the preview,
        // confirmation or join boundary. Null means a public admission,
        // zero means an invitation whose sender Steam hasn't supplied yet.
        public static bool SuppliesSender(ulong active,ulong? known,ulong lobby,ulong sender)=>
            active!=0 && active==lobby && known==0 && sender!=0;

        void ExpireRooms(double now)
        {
            for(int i=0;i<ignoredRooms.Length;i++)
                if(ignoredRooms[i].until<=now)ignoredRooms[i]=default;
        }

        public void Ignore(ulong lobby,ulong sender,double now)
        {
            if(lobby==0 || sender==0 || !double.IsFinite(now) || now<0)return;
            if(Target==lobby && (Sender==0 || Sender==sender))Clear();
            // Several blocked overlays can arrive before their launch URLs.
            // Refresh just this room and keep no sender identities.
            ExpireRooms(now);
            int slot=0;
            for(int i=0;i<ignoredRooms.Length;i++)
            {
                if(ignoredRooms[i].lobby==lobby){slot=i;break;}
                if(ignoredRooms[i].until<ignoredRooms[slot].until)slot=i;
            }
            // If the batch exceeds our buffer, pause anonymous launches only
            // until the displaced room expires. Named friends still get through.
            var previous=ignoredRooms[slot];
            if(previous.lobby!=lobby)nextLaunch=Math.Max(nextLaunch,previous.until);
            ignoredRooms[slot]=(lobby,now+DuplicateWindow);
        }

        public bool Begin(ulong target,ulong sender,double now,RideRetry retry=null)
        {
            if(target==0 || !double.IsFinite(now) || now<0)return false;
            ExpireRooms(now);
            // The full-room card already offers this admission. A late URL
            // must not create an anonymous copy that survives a sender block.
            // A different identified friend may still offer the same room.
            if(retry!=null && retry.Invited && retry.Target==target && retry.Available(now) &&
                (sender==0 || sender==retry.Sender))return false;
            if(check.Failed(now))Clear();
            if(Pending)
            {
                // Prioritize an actual overlay invitation over a URL. Reuse
                // the same read if Steam delivered both for this lobby.
                if(sender==0 || Sender!=0)return false;
                if(Target==target){Sender=sender;return false;}
            }
            if(sender==0)
            {
                if(now<nextLaunch)return false;
                foreach(var ignored in ignoredRooms)if(ignored.lobby==target)return false;
                nextLaunch=now+DuplicateWindow;
            }
            notice=null;
            Sender=sender;
            check.Begin(target,now);
            return true;
        }

        public void Clear(){check.Clear();Sender=0;notice=null;}
        public void Observe(ulong lobby,ulong member,bool success)=>check.Observe(lobby,member,success);

        // A failed preview is separate from the current search, retry or ride.
        // Retain only a local message key, never an account, lobby or URL.
        public void Report(string problem,double now,bool ignored)
        {
            if(ignored || Pending || problem is not ("unavailable" or "timeout" or "rideClosed" or "incompatible"))return;
            SetNotice(problem,now);
        }

        void SetNotice(string problem,double now)
        {
            if(!double.IsFinite(now) || now<0)return;
            notice=problem;
            noticeUntil=now+6;
        }

        // Steam can still be attaching the overlay at startup. Recheck each
        // click and remove only our own hint when the player retries.
        public bool CheckOverlay(bool enabled,double now)
        {
            if(!enabled)SetNotice("overlayOff",now);
            else if(notice=="overlayOff")notice=null;
            return enabled;
        }

        public void PrivacySaveFailed(double now)=>SetNotice("privacySaveFailed",now);
        public string Notice(double now)=>now<noticeUntil?notice:null;

        // Do not consult cached metadata until Steam acknowledges this lobby.
        public bool Resolve(double now,Func<ulong,bool?> lookup,out bool? world,out string problem)
        {
            world=null;
            ulong target=Target;
            if(!check.Resolve(now,out problem))return false;
            Sender=0;
            if(problem==null)
            {
                world=lookup(target);
                if(!world.HasValue)problem="incompatible";
            }
            return true;
        }

        public static bool Matches(bool? offered,bool? current)=>offered.HasValue && offered==current;
    }

    // While a passenger checks a different group, keep the original lobby
    // online. Only a response about that lobby's metadata can finish the check.
    public sealed class SteamInviteCheck
    {
        public ulong Target {get;private set;}
        public bool Pending=>Target!=0;
        double deadline,recheckAt;
        int rechecks;
        bool? refreshed;

        internal bool Failed(double now)=>Pending && (refreshed==false || now>=deadline);

        public void Begin(ulong target,double now)
        {
            Clear();
            Target=target;
            deadline=now+10;
        }

        public void Clear()
        {
            Target=0;
            refreshed=null;
            recheckAt=0;
            rechecks=0;
        }

        public void Observe(ulong lobby,ulong member,bool success)
        {
            // A closure wins over a late positive update in the same batch.
            if(Pending && refreshed!=false && lobby==Target && (member==lobby || member==0 && !success))
                refreshed=success;
        }

        // Resolve outside the Steam callback, after checking for lost authority.
        public bool Resolve(double now,out string problem)
        {
            if(!Ready(now,out problem))return false;
            Clear();
            return true;
        }

        bool Ready(double now,out string problem)
        {
            problem=null;
            if(!Pending || now<deadline && !refreshed.HasValue)return false;
            if(now>=deadline)problem="timeout";
            else if(refreshed!=true)problem="rideClosed";
            return true;
        }

        // Only one regular Steam lobby can be held. A passenger switching
        // groups needs a confirmed vacancy before giving up the current one.
        // If the roster lags the metadata, fetch it again after 0.5 s and
        // 1 s, without extending the original ten-second acceptance check.
        public bool ResolveInvitation(double now,bool? offered,bool online,
            Func<ulong,(bool? world,int limit,int count)> inspect,Func<ulong,bool> request,out string problem)
        {
            problem=null;
            if(recheckAt>0 && now<deadline && refreshed!=false)
            {
                if(now<recheckAt)return false;
                recheckAt=0;
                refreshed=null;
                if(request(Target))return false;
                problem="unavailable";
                Clear();
                return true;
            }
            if(!Ready(now,out problem))return false;
            if(problem==null)
            {
                var listing=inspect(Target);
                problem=InvitationProblem(offered,online,listing);
                if(online && problem=="unavailable" && listing.count==0 &&
                    (listing.limit==0 || listing.limit==SteamLobbyPolicy.Capacity) && rechecks<2)
                {
                    double next=now+(rechecks+1)*.5;
                    if(next<deadline)
                    {
                        rechecks++;
                        recheckAt=next;
                        refreshed=null;
                        problem=null;
                        return false;
                    }
                }
            }
            Clear();
            return true;
        }

        public static string CheckDestination(bool matching,int limit,int count)
        {
            // Preserve the current group while Steam lacks population data.
            if(count<1)return "unavailable";
            if(!matching || limit!=SteamLobbyPolicy.Capacity || count>limit)return "incompatible";
            return count==limit?"roomFull":null;
        }

        public static string InvitationProblem(bool? offered,bool online,(bool? world,int limit,int count) listing)
        {
            if(!SteamInvitePreview.Matches(offered,listing.world))return "incompatible";
            if(online)return CheckDestination(true,listing.limit,listing.count);
            // Reject a known mismatch before JoinLobby discloses membership.
            // Steam can omit pre-join counts. A compatible full lobby can
            // still give a solo passenger the normal refusal and retry.
            int capacity=SteamLobbyPolicy.Capacity;
            if(listing.limit>0 && listing.limit!=capacity || listing.count>capacity)return "incompatible";
            return null;
        }

        // Search filters describe the room at query time. A public selection
        // (including a full-room retry) needs its own metadata acknowledgement
        // before Steam may disclose the passenger's membership to that room.
        public bool ResolveListing(double now,bool selected,
            Func<ulong,(bool? world,int limit,int count)> inspect,out string problem)
        {
            ulong target=Target;
            if(!Resolve(now,out problem))return false;
            if(problem==null)problem=ListingProblem(selected,inspect(target));
            return true;
        }

        public static string ListingProblem(bool selected,(bool? world,int limit,int count) listing)=>
            CheckDestination(listing.world==selected,listing.limit,listing.count);
    }

    // Keep a known inviter with the refused destination in memory so a retry
    // cannot turn a blocked friend's invitation into a senderless launch.
    public sealed class RideRetry
    {
        public ulong Target {get;private set;}
        public bool Invited {get;private set;}
        public bool Local {get;private set;}
        ulong sender;
        double expires;

        internal ulong Sender=>sender;
        public void Identify(ulong lobby,ulong user)
        {
            if(Invited && SteamInvitePreview.SuppliesSender(Target,sender,lobby,user))sender=user;
        }

        public void Offer(ulong target,bool invited,bool local,double now,ulong inviter=0)
        {
            Clear();
            if((target==0)!=local || !double.IsFinite(now) || now<0)return;
            Target=target;
            Invited=invited && !local;
            if(Invited)sender=inviter;
            Local=local;
            expires=now+90;
        }

        public bool Available(double now)=>now>=0 && now<expires && (Local || Target!=0);
        public bool TryRestoreInvitation(double now,Func<ulong,bool> ignored,out ulong inviter)
        {
            inviter=0;
            if(!Invited || !Available(now))return false;
            if(sender!=0 && ignored(sender)){Clear();return false;}
            inviter=sender;
            return true;
        }
        public void Clear()
        {
            Target=sender=0;
            Invited=Local=false;
            expires=0;
        }
    }

    // Steam's async calls can finish after cancellation. Each call captures its
    // generation so a stale result can release its membership without changing
    // the passenger's newer session.
    public sealed class SteamLobbyFlow
    {
        public const int ConnectionSeconds=28;
        public enum Stage { Idle, Creating, Browsing, Joining, Connecting, Recovering, Online, WaitingOwner, CheckingListing }
        public enum Readiness { Waiting, Ready, Unavailable, Timeout }
        public enum Membership { Current, Retry, Lost }
        public Stage State {get;private set;}
        public int Generation {get;private set;}
        public bool Pending => State!=Stage.Idle && State!=Stage.Online;
        public bool CanOfferInvitation=>State is Stage.Idle or Stage.Online or Stage.Browsing;
        public int Retries {get;private set;}
        public double Deadline {get;private set;}
        public bool Due(double now)=>Pending && now>=Deadline;
        public bool Current(Stage stage,int generation)=>State==stage && Generation==generation;

        // On resume, Steam and Mirror can deliver queued results before the
        // frame's timeout check. A matching generation alone is insufficient.
        public bool CanComplete(Stage stage,int generation,double now)=>
            Current(stage,generation) && Pending && double.IsFinite(now) && now<Deadline;
        public bool CanAdmit(double now)=>CanComplete(Stage.Connecting,Generation,now);

        // Steam can remove a host from the roster before publishing the new
        // owner, even during a reconnect. The caller still applies the normal
        // first-join handoff limit or the existing passenger's retry budget.
        public Membership AssessMembership(IRideDirectory directory,ulong expected,bool steam,Func<ulong,bool> denied)
        {
            ulong self=directory.Self;
            if(self==0 || !directory.Contains(self))return Membership.Lost;
            ulong owner=directory.Owner;
            if(owner!=0 && denied(owner))return Membership.Lost;
            if(owner!=expected)return Membership.Retry;
            if(owner==0)return Membership.Lost;
            if(owner==self || directory.Contains(owner))return Membership.Current;
            return steam || State==Stage.Online?Membership.Retry:Membership.Lost;
        }

        // A cancelled join can complete while another call to the *same*
        // lobby is pending. Steam has already added us. Keep it for the
        // current call, or release it if that call also gets cancelled.
        ulong lateMembership;
        public bool ShouldLeaveLateJoin(ulong arrived,ulong active,ulong pending)
        {
            if(arrived==0 || arrived==active)return false;
            if(arrived!=pending)return true;
            lateMembership=arrived;
            return false;
        }

        public ulong ReleaseLateJoin(ulong active)
        {
            ulong extra=lateMembership;
            lateMembership=0;
            return extra==active?0:extra;
        }

        public int Enter(Stage stage,double now)
        {
            Generation++;
            State=stage;
            if(stage==Stage.Idle || stage==Stage.Online)Retries=0;
            if(stage is not (Stage.WaitingOwner or Stage.Connecting))
            {
                firstLobby=null;
                firstOwner=previousOwner=0;
            }
            Deadline=now+(stage switch {
                Stage.Connecting=>ConnectionSeconds,
                Stage.Browsing=>22,
                Stage.Recovering=>Retries==1?2:5,
                Stage.WaitingOwner=>0,
                _=>16
            });
            return Generation;
        }

        // A newly joined lobby may already be electing a replacement. This
        // passenger is still solo until Welcome, so do not use Recovering or
        // its shared clock and retry budget. Only one handoff is allowed.
        IRideDirectory firstLobby;
        ulong firstOwner,previousOwner;
        double ownerDeadline,electionDeadline;

        public bool AwaitFirstOwner(IRideDirectory directory,double now)
        {
            if(directory==null || !double.IsFinite(now) || Due(now))return false;
            if(State==Stage.Joining)firstLobby=directory;
            else if(State==Stage.Connecting && directory==firstLobby && firstOwner!=0 && previousOwner==0)
            {
                // Disconnect can arrive before Steam's new owner callback.
                // Never retry a refusal from the same host.
                previousOwner=firstOwner;
                electionDeadline=now+2;
            }
            else return false;
            Enter(Stage.WaitingOwner,now);
            ownerDeadline=now+12;
            return true;
        }

        public Readiness FirstOwner(IRideDirectory directory,double now,bool transportIdle,
            Func<ulong,bool> denied,out ulong owner)
        {
            owner=0;
            if(State!=Stage.WaitingOwner || firstLobby==null || directory!=firstLobby || !double.IsFinite(now))
                return Readiness.Unavailable;
            if(now>=ownerDeadline)return Readiness.Timeout;
            if(!Due(now))return Readiness.Waiting;
            ulong current=directory.Owner,self=directory.Self;
            if(self==0 || !directory.Contains(self) || current==self || current!=0 && denied(current))
                return Readiness.Unavailable;
            if(current!=0 && directory.Contains(current))
            {
                if(current==previousOwner)
                {
                    if(now>=electionDeadline)return Readiness.Unavailable;
                }
                else if(transportIdle && directory.Ready(current))
                {
                    firstOwner=owner=current;
                    return Readiness.Ready;
                }
            }
            Deadline=Math.Min(ownerDeadline,now+.25);
            return Readiness.Waiting;
        }

        // A ready owner first observed after the election window expired
        // cannot start a new dial either.
        public bool RecoveryExpired(double now)=>State==Stage.Recovering && now>=ownerDeadline;

        // If the first redial failed and the directory still advertises
        // the same dead socket, reserve five seconds of the final owner
        // window for an election. A new owner can proceed immediately.
        public bool AwaitReplacement(ulong previous,ulong candidate,double now)=>
            State==Stage.Recovering && Retries==2 && previous!=0 && previous==candidate &&
            now<ownerDeadline-7;

        public bool WaitForOwner(double now)
        {
            if(!Due(now) || State!=Stage.Recovering || RecoveryExpired(now))return false;
            Deadline=Math.Min(ownerDeadline,now+.25);
            return true;
        }

        public bool Recover(double now)
        {
            if(State==Stage.Recovering)return true;
            if((State!=Stage.Connecting && State!=Stage.Online) || Retries>=2)return false;
            Retries++;
            Enter(Stage.Recovering,now);
            ownerDeadline=Deadline+12;
            return true;
        }
    }

    // The transport includes raw Steam IDs in normal connection messages.
    // Scope filtering to the lifetime of Steam networking in this process.
    sealed class SteamLobbyLog : ILogHandler, IDisposable
    {
        readonly ILogHandler next;
        public SteamLobbyLog()
        {
            next=Debug.unityLogger.logHandler;
            Debug.unityLogger.logHandler=this;
        }
        public void Dispose()
        {
            if(Debug.unityLogger.logHandler==this)Debug.unityLogger.logHandler=next;
        }

        public void LogFormat(LogType type,UnityEngine.Object context,string format,params object[] args)
        {
            string message=format??"";
            if(args!=null && args.Length>0)
            {
                try {message=string.Format(CultureInfo.CurrentCulture,message,args);}
                catch(FormatException) { /* Forward the template if a plug-in supplies invalid format items. */ }
            }
            next.LogFormat(type,context,"{0}",SteamLobbyPolicy.Redact(message));
        }

        public void LogException(Exception error,UnityEngine.Object context)
        {
            string report=error.ToString();
            string filtered=SteamLobbyPolicy.Redact(report);
            if(filtered==report)next.LogException(error,context);
            else next.LogFormat(LogType.Exception,context,"{0}",filtered);
        }
    }
}
