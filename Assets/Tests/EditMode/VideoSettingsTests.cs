using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class VideoSettingsTests
    {
        [Test]
        public void AllPresetsRetainPacingAndRoundTrip()
        {
            for(int level=0;level<4;level++)
            for(int cap=0;cap<VideoSettings.Rates.Length;cap++)
            {
                var state=VideoSettings.Preset(level,cap);
                Assert.That(state.Valid);
                Assert.That(state.Quality,Is.EqualTo(level));
                Assert.That(state.frameRate,Is.EqualTo(cap));
                Assert.That(VideoSettings.Decode(JsonUtility.ToJson(state)),Is.EqualTo(state));
                state.bloom=!state.bloom;
                Assert.That(state.Quality,Is.EqualTo(-1));
            }
        }

        [Test]
        public void CameraControlsAreIndependentOfQualityAndCompatibleWithEarlierSaves()
        {
            var config=VideoSettings.Decode("{\"detail\":1,\"scale\":3,\"aa\":2,\"frameRate\":1}");
            Assert.That(config.detail,Is.EqualTo(1));
            Assert.That(config.FieldOfView,Is.EqualTo(66));
            Assert.That(config.Motion,Is.EqualTo(1));
            Assert.That(config.Exposure,Is.Zero);
            Assert.That(config.film,Is.Zero);
            Assert.That(config.grain,Is.Zero);
            config.film=3;config.grain=2;
            config.angleStep=5;config.motionReduction=2;config.exposureStep=-8;
            config=config.WithQuality(3);
            Assert.That(config.Valid);
            Assert.That(config.Quality,Is.EqualTo(3));
            Assert.That(config.Motion,Is.Zero);
            Assert.That(config.film,Is.EqualTo(3));
            Assert.That(config.grain,Is.EqualTo(2));
            Assert.That(config.FieldOfView,Is.EqualTo(86));
            Assert.That(config.Exposure,Is.EqualTo(-.8f).Within(.0001f));
            Assert.That(VideoSettings.Decode(JsonUtility.ToJson(config)),Is.EqualTo(config));
        }

        [TestCase("{\"detail\":1,\"frameRate\":2,\"angleStep\":-5}")]
        [TestCase("{\"detail\":1,\"frameRate\":2,\"motionReduction\":3}")]
        [TestCase("{\"detail\":1,\"frameRate\":2,\"exposureStep\":9}")]
        [TestCase("{\"detail\":1,\"frameRate\":2,\"film\":4}")]
        [TestCase("{\"detail\":1,\"frameRate\":2,\"grain\":-1}")]
        [TestCase(null)]
        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"detail\":2,\"frameRate\":-1}")]
        [TestCase("{\"detail\":99,\"frameRate\":0}")]
        [TestCase("{\"detail\":1,\"frameRate\":4,\"scale\":789}")]
        public void InvalidConfigurationRestoresSafeDefaults(string damaged)
        {
            Assert.That(VideoSettings.Decode(damaged),Is.EqualTo(VideoSettings.Preset(2)));
        }
    }
}
