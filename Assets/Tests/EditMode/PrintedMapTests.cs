using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PrintedMapTests
    {
        [Test]
        public void PrintedStripsUseTheFullTableIncludingTheDemoAndTheLoop()
        {
            var routes=new TokyoNetwork(false);
            var demo=new TokyoNetwork(true);
            var rows=Resources.Load<TextAsset>("Tokyo1980").text.Split('\n')
                .Where(row=>row.StartsWith("@")).Select(row=>row.Split('|')[0].Substring(1)).ToArray();
            Assert.That(rows.Length,Is.InRange(1,32));
            foreach(var line in routes.Lines.Concat(demo.Lines))
                Assert.That(rows[line.Diagram],Is.EqualTo(line.Code));
            Assert.That(routes.Line("M").Index("西新宿"),Is.Negative);
            var loop=routes.Line("JY");
            Assert.That(loop.Stops[loop.Count].Name,Is.EqualTo(loop.Stops[0].Name));
            var sheet=Resources.Load<Texture2D>("Showa/CarriageMaps");
            Assert.That(sheet.width,Is.EqualTo(4096));
            Assert.That(sheet.height,Is.EqualTo(4096));
            Assert.That(sheet.mipmapCount,Is.GreaterThan(1));
        }
    }
}
