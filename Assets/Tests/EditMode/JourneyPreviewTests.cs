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
