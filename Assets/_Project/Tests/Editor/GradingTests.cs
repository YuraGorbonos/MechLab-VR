using NUnit.Framework;
using SkillForge.Core;

namespace SkillForge.Tests
{
    public class GradingTests
    {
        [Test]
        public void AllStepsWithoutErrorsScoreHundred()
        {
            Assert.AreEqual(100f, Grading.Score(8, 8, 0));
        }

        [Test]
        public void EachRejectedActionCostsTenPoints()
        {
            Assert.AreEqual(80f, Grading.Score(8, 8, 2));
        }

        [Test]
        public void UnfinishedSessionScoresItsCompletedShare()
        {
            Assert.AreEqual(50f, Grading.Score(4, 8, 0));
        }

        [Test]
        public void ScoreNeverDropsBelowZero()
        {
            Assert.AreEqual(0f, Grading.Score(1, 8, 5));
        }

        [Test]
        public void ScenarioWithoutStepsScoresZero()
        {
            Assert.AreEqual(0f, Grading.Score(0, 0, 0));
        }

        [TestCase(100f, "A")]
        [TestCase(90f, "A")]
        [TestCase(89.9f, "B")]
        [TestCase(75f, "B")]
        [TestCase(60f, "C")]
        [TestCase(40f, "D")]
        [TestCase(39.9f, "F")]
        public void GradeFollowsThresholds(float score, string grade)
        {
            Assert.AreEqual(grade, Grading.GradeFor(score));
        }
    }
}
