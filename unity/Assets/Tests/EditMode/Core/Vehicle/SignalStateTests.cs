using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class SignalStateTests
    {
        [Test]
        public void LeftCancelsRightAndTogglesOff()
        {
            var state = new SignalState();
            state.PressRight();
            Assert.IsTrue(state.Right);
            Assert.IsFalse(state.Left);
            state.PressLeft();
            Assert.IsTrue(state.Left);
            Assert.IsFalse(state.Right);
            Assert.IsFalse(state.Hazards);
            state.PressLeft();
            Assert.IsFalse(state.Left);
            Assert.IsFalse(state.Right);
        }

        [Test]
        public void RightCancelsLeftAndTogglesOff()
        {
            var state = new SignalState();
            state.PressLeft();
            state.PressRight();
            Assert.IsTrue(state.Right);
            Assert.IsFalse(state.Left);
            state.PressRight();
            Assert.IsFalse(state.Right);
            Assert.IsFalse(state.Left);
        }

        [Test]
        public void HazardsClearTurnSignalsAndToggleOff()
        {
            var state = new SignalState();
            state.PressLeft();
            state.PressHazards();
            Assert.IsTrue(state.Hazards);
            Assert.IsFalse(state.Left);
            Assert.IsFalse(state.Right);
            state.PressRight();
            state.PressHazards();
            Assert.IsTrue(state.Hazards);
            Assert.IsFalse(state.Left);
            Assert.IsFalse(state.Right);
            state.PressHazards();
            Assert.IsFalse(state.Hazards);
            Assert.IsFalse(state.Left);
            Assert.IsFalse(state.Right);
        }

        [Test]
        public void TurnSignalClearsHazards()
        {
            var state = new SignalState();
            state.PressHazards();
            state.PressLeft();
            Assert.IsFalse(state.Hazards);
            Assert.IsTrue(state.Left);
            state.PressHazards();
            state.PressRight();
            Assert.IsFalse(state.Hazards);
            Assert.IsTrue(state.Right);
            Assert.IsFalse(state.Left);
        }

        [Test]
        public void BlinkFlipsEveryPointFourFiveSeconds()
        {
            var state = new SignalState();
            state.PressLeft();
            Assert.IsFalse(state.BlinkOn);
            Assert.IsFalse(state.LeftLamp);
            state.Step(0.44f);
            Assert.IsFalse(state.BlinkOn);
            state.Step(0.01f);
            Assert.IsTrue(state.BlinkOn);
            Assert.IsTrue(state.LeftLamp);
            Assert.IsFalse(state.RightLamp);
            state.Step(SignalState.BlinkSeconds);
            Assert.IsFalse(state.BlinkOn);
            Assert.IsFalse(state.LeftLamp);
        }

        [Test]
        public void ALongStepTogglesBlinkOnce()
        {
            var state = new SignalState();
            state.PressHazards();
            state.Step(1.2f);
            Assert.IsTrue(state.BlinkOn);
            Assert.IsTrue(state.LeftLamp);
            Assert.IsTrue(state.RightLamp);
            state.Step(0.2f);
            Assert.IsTrue(state.BlinkOn);
        }

        [Test]
        public void LampsStayDarkWhenNothingIsSelected()
        {
            var state = new SignalState();
            state.Step(SignalState.BlinkSeconds);
            Assert.IsTrue(state.BlinkOn);
            Assert.IsFalse(state.LeftLamp);
            Assert.IsFalse(state.RightLamp);
        }
    }
}
