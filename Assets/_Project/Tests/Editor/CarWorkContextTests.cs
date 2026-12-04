using NUnit.Framework;
using SkillForge.Core;
using SkillForge.WorkContexts;

namespace SkillForge.Tests
{
    public class CarWorkContextTests
    {
        private readonly CarWorkContext _car = new();

        [Test]
        public void RemovedPartIsReportedUntilInstalled()
        {
            _car.ApplyAction(new Intention { targetObject = "caliper_front_left", action = "remove" });
            CollectionAssert.AreEqual(new[] { "caliper_front_left" }, _car.GetRemovedTargetIds());

            _car.ApplyAction(new Intention { targetObject = "caliper_front_left", action = "install" });
            CollectionAssert.IsEmpty(_car.GetRemovedTargetIds());
        }

        [Test]
        public void ResetStateReturnsRemovedParts()
        {
            _car.ApplyAction(new Intention { targetObject = "brake_pad_front_left", action = "remove" });

            _car.ResetState();

            CollectionAssert.IsEmpty(_car.GetRemovedTargetIds());
        }
    }
}
