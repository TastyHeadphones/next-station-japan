using Mirror.FizzySteam;

namespace Shiosai
{
    // Mirror receives before Journey.Update. Hold incoming packets until the
    // main loop can close the old session outside a transport callback.
    public sealed class SteamRideTransport : FizzySteamworks
    {
        public SteamAccountGate Account {get;set;}

        public override void ServerEarlyUpdate()
        {
            if(ServerActive() && Account?.Check()==true)base.ServerEarlyUpdate();
        }

        public override void ClientEarlyUpdate()
        {
            if(ClientActive() && Account?.Check()==true)base.ClientEarlyUpdate();
        }

        public override void ServerLateUpdate()
        {
            if(ServerActive() && Account?.Check()==true)base.ServerLateUpdate();
        }

        public override void ClientLateUpdate()
        {
            if(ClientActive() && Account?.Check()==true)base.ClientLateUpdate();
        }

        // Always let Fizzy detach sockets and notify Mirror, even after the
        // client disappears. Only tolerate the pinned Steamworks.NET
        // InteropHelp.TestIfAvailableClient failure during terminal cleanup.
        bool MissingClient(System.InvalidOperationException error)=>
            Account?.Lost==true && error.Message=="Steamworks is not initialized.";

        public override void ClientDisconnect()
        {
            try {base.ClientDisconnect();}
            catch(System.InvalidOperationException error) when(MissingClient(error)){}
        }

        public override void ServerDisconnect(int connectionId)
        {
            try {base.ServerDisconnect(connectionId);}
            catch(System.InvalidOperationException error) when(MissingClient(error)){}
        }

        public override void ServerStop()
        {
            try {base.ServerStop();}
            catch(System.InvalidOperationException error) when(MissingClient(error)){}
        }

        public override void ServerSend(int connectionId,System.ArraySegment<byte> data,int channelId)
        {
            if(Account?.Lost==false)base.ServerSend(connectionId,data,channelId);
        }

        public override void ClientSend(System.ArraySegment<byte> data,int channelId)
        {
            if(Account?.Lost==false)base.ClientSend(data,channelId);
        }
    }
}
