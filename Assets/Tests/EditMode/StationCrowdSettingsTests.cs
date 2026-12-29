using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class StationCrowdSettingsTests
    {
        [Test]
        public void EarlierGraphicsSaveKeepsItsChoicesWithNormalCrowds()
        {
            var settings=VideoSettings.Decode(
                "{\"detail\":1,\"scale\":5,\"aa\":3,\"frameRate\":4,\"angleStep\":-2,\"film\":3}");
            Assert.That(settings.Valid);
            Assert.That(settings.crowd,Is.Zero);
            Assert.That(settings.CrowdLimit,Is.EqualTo(24));
            Assert.That(settings.detail,Is.EqualTo(1));
            Assert.That(settings.scale,Is.EqualTo(5));
            Assert.That(settings.frameRate,Is.EqualTo(4));
            Assert.That(settings.angleStep,Is.EqualTo(-2));
            Assert.That(settings.film,Is.EqualTo(3));
        }

        [TestCase(-2,0)]
        [TestCase(-1,12)]
        [TestCase(0,24)]
        [TestCase(1,36)]
        public void DensityIsIndependentOfQualityAndSurvivesSaving(int density,int limit)
        {
            var settings=VideoSettings.Preset(2,3);
            settings.crowd=density;
            Assert.That(settings.Quality,Is.EqualTo(2));
            for(int preset=0;preset<=3;preset++)
            {
                settings=settings.WithQuality(preset);
                Assert.That(settings.Valid);
                Assert.That(settings.crowd,Is.EqualTo(density));
                Assert.That(settings.CrowdLimit,Is.EqualTo(limit));
                Assert.That(settings.Quality,Is.EqualTo(preset));
                Assert.That(VideoSettings.Decode(JsonUtility.ToJson(settings)),Is.EqualTo(settings));
            }
        }

        [TestCase(-3)]
        [TestCase(2)]
        public void InvalidDensityCannotIndexTheMenu(int density)
        {
            var settings=VideoSettings.Preset(1);
            settings.crowd=density;
            Assert.That(settings.Valid,Is.False);
            Assert.That(VideoSettings.Decode(JsonUtility.ToJson(settings)),Is.EqualTo(VideoSettings.Preset(2)));
        }

        [Test]
        public void EveryLanguageHasDistinctCrowdLevels()
        {
            using var words=new Words("english");
            foreach(var table in words.Tables)
            {
                var labels=new HashSet<string>();
                foreach(string key in new[]{"stationCrowds","off","crowdLight","crowdNormal","crowdBusy"})
                {
                    string label=table.GetEntry(key)?.LocalizedValue;
                    Assert.That(string.IsNullOrWhiteSpace(label),Is.False,key);
                    Assert.That(labels.Add(label),Is.True,key);
                }
            }
        }
    }
}
