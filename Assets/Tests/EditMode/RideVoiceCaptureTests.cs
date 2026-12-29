using NUnit.Framework;
using Steamworks;

namespace Shiosai.Tests
{
    public sealed class RideVoiceCaptureTests
    {
        // A synthetic source exercises only the state machine. No device,
        // Steam client, codec, mixer or audio output is used by these tests.
        sealed class Input : IRideVoiceInput
        {
            public int Starts,Stops,Reads;
            public EVoiceResult Result=EVoiceResult.k_EVoiceResultOK;
            public uint Size=1;
            public void Start()=>Starts++;
            public void Stop()=>Stops++;
            public EVoiceResult Read(byte[] buffer,out uint count)
            {
                buffer[0]=(byte)++Reads;
                count=Size;
                return Result;
            }
        }

        Input input;
        RideVoiceCapture capture;
        bool recording,drain;

        [SetUp]
        public void Setup()
        {
            input=new Input();
            capture=new RideVoiceCapture(input);
            recording=drain=false;
        }

        byte[] Tick(bool allowed,bool held,bool pressed=false)=>
            capture.Tick(allowed,held,pressed,ref recording,ref drain);

        void StartSpeaking()
        {
            Assert.That(Tick(true,false),Is.Null);
            Assert.That(Tick(true,true,true),Is.EqualTo(new byte[]{1}));
            Assert.That(recording && drain);
            Assert.That(input.Starts,Is.EqualTo(1));
        }

        [Test]
        public void KeyHeldAcrossConsentMenuOrFocusDoesNotOpenMicrophone()
        {
            Assert.That(Tick(false,true,true),Is.Null);
            Assert.That(Tick(true,true,true),Is.Null);
            Assert.That(Tick(true,true),Is.Null);
            Assert.That(Tick(true,false),Is.Null);
            Assert.That(Tick(true,true),Is.Null); // No fresh press event.
            Assert.That(input.Starts+input.Reads+input.Stops,Is.Zero);
            StartSpeaking();
            Assert.That(Tick(true,true),Is.EqualTo(new byte[]{2}));
        }

        [Test]
        public void InterruptStopsOnceAndRequiresAnotherDeliberatePress()
        {
            StartSpeaking();
            capture.Interrupt(ref recording,ref drain);
            capture.Interrupt(ref recording,ref drain);
            Assert.That(input.Stops,Is.EqualTo(1));
            Assert.That(recording,Is.False);
            Assert.That(drain);
            Assert.That(Tick(false,true),Is.Null);
            Assert.That(Tick(true,true),Is.Null);
            input.Result=EVoiceResult.k_EVoiceResultNotRecording;
            Assert.That(Tick(true,true),Is.Null);
            Assert.That(drain,Is.False);
            input.Result=EVoiceResult.k_EVoiceResultOK;
            Assert.That(Tick(true,true,true),Is.Null);
            Assert.That(input.Starts,Is.EqualTo(1));
            Assert.That(Tick(true,false),Is.Null);
            Assert.That(Tick(true,true,true),Is.EqualTo(new byte[]{5}));
        }

        [Test]
        public void RapidRepressCannotTransmitThePreviousCaptureTail()
        {
            StartSpeaking();
            Assert.That(Tick(true,false),Is.Null);
            Assert.That(Tick(true,true,true),Is.Null);
            input.Result=EVoiceResult.k_EVoiceResultNoData;
            Assert.That(Tick(true,true),Is.Null);
            Assert.That(drain);
            Assert.That(input.Starts,Is.EqualTo(1));
            input.Result=EVoiceResult.k_EVoiceResultNotRecording;
            Assert.That(Tick(true,true),Is.Null);
            Assert.That(drain,Is.False);
            input.Result=EVoiceResult.k_EVoiceResultOK;
            Assert.That(Tick(true,true),Is.EqualTo(new byte[]{6}));
            Assert.That(input.Starts,Is.EqualTo(2));
            Assert.That(input.Stops,Is.EqualTo(1));
        }

        [Test]
        public void LosingPermissionDuringDrainForgetsAnotherQueuedPress()
        {
            StartSpeaking();
            Tick(true,false);
            Tick(true,true,true);
            Assert.That(Tick(false,true),Is.Null);
            input.Result=EVoiceResult.k_EVoiceResultNotRecording;
            Assert.That(Tick(false,true),Is.Null);
            Assert.That(Tick(true,true),Is.Null);
            Assert.That(input.Starts,Is.EqualTo(1));
            Assert.That(input.Stops,Is.EqualTo(1));
            Assert.That(recording || drain,Is.False);
        }

        [Test]
        public void UnexpectedStopCannotReopenOnAKeyStillHeldDown()
        {
            StartSpeaking();
            input.Result=EVoiceResult.k_EVoiceResultNotRecording;
            Assert.That(Tick(true,true),Is.Null);
            Assert.That(recording || drain,Is.False);
            input.Result=EVoiceResult.k_EVoiceResultOK;
            Assert.That(Tick(true,true),Is.Null);
            Assert.That(input.Starts,Is.EqualTo(1));
        }

        [Test]
        public void EmptyOversizedOrCorruptReadsAreNeverRelayed()
        {
            StartSpeaking();
            input.Size=0;
            Assert.That(Tick(true,true),Is.Null);
            input.Size=4097;
            Assert.That(Tick(true,true),Is.Null);
            input.Size=4096;
            input.Result=EVoiceResult.k_EVoiceResultDataCorrupted;
            Assert.That(Tick(true,true),Is.Null);
            input.Result=EVoiceResult.k_EVoiceResultOK;
            Assert.That(Tick(true,true).Length,Is.EqualTo(4096));
        }
    }
}
