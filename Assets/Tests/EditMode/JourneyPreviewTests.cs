using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class JourneyPreviewTests
    {
        // Read the shipped table without changing the player's language preference.
        static string[] Translations(string key)
        {
            var rows=Resources.Load<TextAsset>("Passenger").text.Split('\n');
            var fields=rows.Single(row=>row.StartsWith(key+"|",StringComparison.Ordinal)).TrimEnd().Split('|');
            Assert.That(fields.Length,Is.EqualTo(Words.Codes.Length+1),key);
            return fields.Skip(1).ToArray();
        }

        static void Claims(string key,params int[] values)
        {
            foreach(var translation in Translations(key))
                foreach(int count in values)
                    Assert.That(Regex.IsMatch(translation,@"(?<!\d)"+count.ToString(CultureInfo.InvariantCulture)+@"(?!\d)"),
                        Is.True,key+" — "+translation);
        }

        [Test]
        public void EditionCountsMatchTheSelectableNetworkAndJournal()
        {
            var demo=new TokyoNetwork(true);
            var full=new TokyoNetwork(false);
            int tickets=new TravelJournal(full).Tickets.Length;
            int free=new TravelJournal(demo).Tickets.Length;
            Claims("journeySample",demo.Lines.Count,free);
            Claims("journeyNetwork",full.Lines.Count(l=>!l.National),full.Lines.Count(l=>l.National));
            Claims("journeyRoutes",full.Lines.Count);
            Claims("journeyTickets",tickets,free);
            Claims("journeyScope",tickets,free,full.Lines.Count);
        }

        [Test]
        public void PreviewCountsServicePatternsInEveryLanguage()
        {
            // Local and rapid services can share tracks. Use the same unit on both views.
            string[] services={"services","运营路线","маршрут","servicios","serviços",
                               "Verbindungen","dessertes","系統","połączeń","운행 계통"};
            Assert.That(services.Length,Is.EqualTo(Words.Codes.Length));
            foreach(string key in new[]{"journeyScope","journeyRoutes"})
            {
                var values=Translations(key);
                for(int i=0;i<values.Length;i++)
                    StringAssert.Contains(services[i],values[i],key+" "+Words.Codes[i]);
            }
        }

        [Test]
        public void JournalAndDemoUseTheSameServiceUnitForLocalAndRapid()
        {
            // Match stems so a single stamp and a count of services can use
            // different inflections. Keep physical line labels in the atlas.
            string[] service={"service","运营路线","маршрут","servicio","serviço",
                              "Verbindung","desserte","系統","połącz","운행 계통"};
            Assert.That(service.Length,Is.EqualTo(Words.Codes.Length));
            var lines=Translations("lines");
            foreach(string key in new[]{"services","journalTip","newStamp","journeySample","journeyNetwork"})
            {
                var values=Translations(key);
                for(int i=0;i<values.Length;i++)
                {
                    string context=key+" "+Words.Codes[i];
                    Assert.That(values[i].IndexOf(service[i],StringComparison.OrdinalIgnoreCase),
                        Is.GreaterThanOrEqualTo(0),context);
                    if(key=="services")
                        Assert.That(values[i],Is.Not.EqualTo(lines[i]),context);
                }
            }
        }

        [Test]
        public void AccountChangeRecoveryPointsBackToTheSteamLibrary()
        {
            string[] library={"library","库","библиотек","biblioteca","biblioteca",
                              "Bibliothek","bibliothèque","ライブラリ","bibliotek","라이브러리"};
            var instructions=Translations("steamAccountChanged");
            Assert.That(library.Length,Is.EqualTo(instructions.Length));
            for(int i=0;i<instructions.Length;i++)
            {
                StringAssert.Contains("Steam",instructions[i],Words.Codes[i]);
                Assert.That(instructions[i].IndexOf(library[i],StringComparison.OrdinalIgnoreCase),
                    Is.GreaterThanOrEqualTo(0),Words.Codes[i]);
            }
        }

        [Test]
        public void StampCopyIdentifiesThisDeviceAndDisclosesCloudSync()
        {
            string[] device={"this device","本机","этом устройстве","este dispositivo","neste dispositivo",
                             "diesem Gerät","cet appareil","この端末","tym urządzeniu","이 기기"};
            Assert.That(device.Length,Is.EqualTo(Words.Codes.Length));
            string[] login={"same computer login","同一用户","тем же пользователем","mismo usuario",
                            "mesmo usuário","demselben Benutzerkonto","Même compte","同じユーザー",
                            "tym samym koncie","같은 사용자"};
            var source=Translations("demoImportShared");
            var preview=Translations("journeyStamps");
            for(int i=0;i<preview.Length;i++)
            {
                StringAssert.Contains(device[i].ToLowerInvariant(),source[i].ToLowerInvariant(),Words.Codes[i]);
                StringAssert.Contains(login[i],preview[i],Words.Codes[i]);
            }
            foreach(var warning in Translations("demoImportWarn"))
                StringAssert.Contains("Steam Cloud",warning);
            foreach(string key in new[]{"demoImport","demoImportTitle","demoImportBody","demoImportAccept",
                                        "demoImportDone","demoImportFailed","demoImportProfile","demoImportOffline"})
                Assert.That(Translations(key).Any(string.IsNullOrWhiteSpace),Is.False,key);
        }

        [Test]
        public void StampSelectionHasLocalizedLabelsAndAnOfflineNoticeWithoutCloudClaims()
        {
            foreach(string key in new[]{"demoImportPaper","demoImportTip","demoImportAdded",
                                        "demoImportNone","demoImportNew"})
                Assert.That(Translations(key).Any(string.IsNullOrWhiteSpace),Is.False,key);

            var local=Translations("demoImportLocal");
            for(int i=0;i<local.Length;i++)
            {
                Assert.That(string.IsNullOrWhiteSpace(local[i]),Is.False,Words.Codes[i]);
                Assert.That(local[i].IndexOf("Steam",StringComparison.OrdinalIgnoreCase),Is.EqualTo(-1),Words.Codes[i]);
                Assert.That(local[i].IndexOf("Cloud",StringComparison.OrdinalIgnoreCase),Is.EqualTo(-1),Words.Codes[i]);
            }
        }

        [Test]
        public void PrintedExamplesMatchPlayableJourneysWithoutExpandingDemoAccess()
        {
            var full=TransferTickets.All(new TokyoNetwork(false));
            var demo=TransferTickets.All(new TokyoNetwork(true));
            string Name(TokyoStop stop)=>stop.Name+"|"+stop.Roman;
            int[] numbers={2,9,11,13,15};
            for(int i=0;i<numbers.Length;i++)
            {
                var row=Journey.TransferExample(i);
                var t=full.Single(ticket=>ticket.Ordinal==numbers[i]);
                Assert.That(row.number,Is.EqualTo(t.Ordinal));
                Assert.That(row.origin,Is.EqualTo(Name(t.First.Stops[t.Origin])));
                Assert.That(row.hub,Is.EqualTo(Name(t.First.Stops[t.FirstHub])));
                Assert.That(row.hub,Is.EqualTo(Name(t.Second.Stops[t.SecondHub])));
                Assert.That(row.destination,Is.EqualTo(Name(t.Second.Stops[t.Destination])));
                Assert.That((row.first,row.second),Is.EqualTo((t.First.Code,t.Second.Code)));
                Assert.That((row.firstInk,row.secondInk),Is.EqualTo((t.First.Colour,t.Second.Colour)));
                Assert.That(Translations(row.tip).Any(string.IsNullOrWhiteSpace),Is.False);
                Assert.That(demo.Any(ticket=>ticket.Id==t.Id),Is.EqualTo(i==0));
                Assert.That(row.number<=TransferTickets.DemoTotal,Is.EqualTo(i==0));
            }
            Claims("journeyWalk",full.Select(t=>t.First.Stops[t.FirstHub].Name).Distinct().Count()-1);
        }

        [Test]
        public void TransferGuideKeepsShiosaiInBothEditionsAndMakesNoSteamPromises()
        {
            string[] coast={"Shiosai","潮彩","Сиосай","Shiosai","Shiosai","Shiosai","Shiosai","潮彩","Shiosai","시오사이"};
            var sample=Translations("journeySample");
            for(int i=0;i<sample.Length;i++)StringAssert.Contains(coast[i],sample[i],Words.Codes[i]);
            foreach(string key in new[]{"journeyTransfers","journeyWalk","journeyThrough","journeyBoth","journeyFull",
                                        "journeyPreviewBack","journeyTickets","journeyStamps","journeySample"})
                foreach(var translation in Translations(key))
                {
                    Assert.That(string.IsNullOrWhiteSpace(translation),Is.False,key);
                    StringAssert.DoesNotContain("Steam",translation,key);
                }
        }
    }
}
