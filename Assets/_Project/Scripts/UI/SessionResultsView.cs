using System;
using System.Collections;
using System.Linq;
using SkillForge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SkillForge.UI
{
    public sealed class SessionResultsView : MonoBehaviour
    {
        private const float RevealDelay = 1.8f;

        [SerializeField] private Text _title;
        [SerializeField] private Text _summary;
        [SerializeField] private Button _returnButton;

        public void Show(SessionReport report, Transform head, float floorHeight, Action returnToMenu)
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }

            transform.SetPositionAndRotation(
                new Vector3(head.position.x, floorHeight, head.position.z),
                Quaternion.LookRotation(forward));

            var board = _title.canvas.transform;
            var boardPosition = board.localPosition;
            boardPosition.y = head.position.y - floorHeight;
            board.localPosition = boardPosition;

            _returnButton.onClick.AddListener(() => returnToMenu());
            _title.text = "Смена завершена!";
            _summary.text = report.score >= 90f ? "Отличная работа!" :
                            report.score >= 60f ? "Сценарий выполнен." : "Повторите сценарий.";
            _returnButton.gameObject.SetActive(false);
            StartCoroutine(Reveal(report));
        }

        private IEnumerator Reveal(SessionReport report)
        {
            yield return new WaitForSecondsRealtime(RevealDelay);

            var errors = report.actionLog?.Count(entry => !entry.success) ?? 0;
            var duration = TimeSpan.FromSeconds(report.durationSeconds);
            _summary.text = $"Шаги {report.completedSteps}/{report.totalSteps}   ·   Ошибки {errors}\n"
                            + $"Результат {report.score:0.#}%   ·   Время {(int)duration.TotalMinutes:00}:{duration.Seconds:00}";
            _returnButton.gameObject.SetActive(true);
        }
    }
}
