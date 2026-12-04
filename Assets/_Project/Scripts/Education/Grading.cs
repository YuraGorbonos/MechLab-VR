using System;

namespace SkillForge.Core
{
    // The score formula and grade thresholds shared by the session report, the HTML file and the results screen.
    public static class Grading
    {
        public const float ExcellentScore = 90f;
        public const float GoodScore = 75f;
        public const float PassingScore = 60f;
        public const float PoorScore = 40f;

        private const float ErrorPenalty = 10f;

        public static float Score(int completedSteps, int totalSteps, int errorCount)
        {
            var completedShare = totalSteps > 0 ? (float)completedSteps / totalSteps : 0f;
            return Math.Max(0f, 100f * completedShare - ErrorPenalty * errorCount);
        }

        public static string GradeFor(float score)
        {
            return score >= ExcellentScore ? "A" :
                   score >= GoodScore ? "B" :
                   score >= PassingScore ? "C" :
                   score >= PoorScore ? "D" : "F";
        }
    }
}
