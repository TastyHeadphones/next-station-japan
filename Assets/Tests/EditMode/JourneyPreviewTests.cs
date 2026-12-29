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
            // Local and rapid services can share tracks. The short footer and
            // private ride caption must use the same unit as the details page.
            string[] services={"services","运营路线","маршрут","servicios","serviços",
                               "Verbindungen","dessertes","系統","połączeń","운행 계통"};
            Assert.That(services.Length,Is.EqualTo(Words.Codes.Length));
            foreach(string key in new[]{"journeyScope","journeyRoutes","journeyTogether"})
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
            foreach(string key in new[]{"journeyStamps","demoImportShared"})
            {
                var values=Translations(key);
                for(int i=0;i<values.Length;i++)
                    Assert.That(values[i].IndexOf(device[i],StringComparison.OrdinalIgnoreCase),
                        Is.GreaterThanOrEqualTo(0),key+" "+Words.Codes[i]);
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
        public void PrivateRideScopeIncludesBothWorldsAndDistinguishesTheExample()
        {
            var network=new TokyoNetwork(false);
            var book=new TravelJournal(network);
            var standard=new RideScope(SampleTrip.Mode.Standard);
            Assert.That(standard.CanJoin(true) && standard.CanJoin(false));
            Claims("journeyTogether",network.Lines.Count,book.Tickets.Length);
            Claims("journeyExample",book.Tickets.Single(t=>t.Id=="suidobashi-kanda").Ordinal);
            foreach(var title in Translations("journeyPrivate"))StringAssert.Contains("Steam",title);
            string[] coast={"Shiosai","潮彩","Сиосай","Shiosai","Shiosai","Shiosai","Shiosai","潮彩","Shiosai","시오사이"};
            foreach(string key in new[]{"journeySample","journeyTogether"})
            {
                var values=Translations(key);
                Assert.That(values.Length,Is.EqualTo(coast.Length));
                for(int i=0;i<values.Length;i++)StringAssert.Contains(coast[i],values[i],Words.Codes[i]);
            }
        }
    }
}
