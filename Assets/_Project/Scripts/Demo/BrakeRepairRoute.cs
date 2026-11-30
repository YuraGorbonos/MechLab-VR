using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SkillForge.Demo
{
    public sealed class BrakeRepairRoute : MonoBehaviour
    {
        private const float BoltHandReach = 0.35f;

        [SerializeField] private XRGrabInteractable _wrench;
        [SerializeField] private Transform _wrenchTip;
        [SerializeField] private SphereCollider _boltContact;
        [SerializeField] private XRInputModalityManager _inputRig;

        public event Action Confirmed;

        public bool HandlesShortcut => _stepId == "loosen_bolts" || _stepId == "tighten_bolts";
        public Transform WrenchTarget => HandlesShortcut && !_wrench.isSelected ? _wrench.transform : null;

        private string _stepId;
        private bool _confirmed;

        private void OnEnable()
        {
            _wrench.activated.AddListener(OnWrenchActivated);
        }

        private void OnDisable()
        {
            _wrench.activated.RemoveListener(OnWrenchActivated);
        }

        public void SetStep(string stepId)
        {
            if (_stepId == stepId)
            {
                return;
            }

            _stepId = stepId;
            _confirmed = false;
        }

        private void Update()
        {
            if (!HandlesShortcut || _confirmed || !_wrench.isSelected)
            {
                return;
            }

            var holder = _wrench.interactorsSelecting[0].transform;
            if (holder.IsChildOf(_inputRig.leftHand.transform) || holder.IsChildOf(_inputRig.rightHand.transform))
            {
                TryConfirmBolt();
            }
        }

        private void OnWrenchActivated(ActivateEventArgs args)
        {
            if (_wrench.isSelected && ReferenceEquals(_wrench.interactorsSelecting[0], args.interactorObject))
            {
                TryConfirmBolt();
            }
        }

        private void TryConfirmBolt()
        {
            if (!HandlesShortcut || _confirmed || !_wrench.isSelected)
            {
                return;
            }

            var holderPosition = _wrench.interactorsSelecting[0].transform.position;
            if ((holderPosition - _boltContact.bounds.center).sqrMagnitude > BoltHandReach * BoltHandReach)
            {
                return;
            }

            var tip = _wrenchTip.position;
            var closestPoint = _boltContact.ClosestPoint(tip);
            if ((tip - closestPoint).sqrMagnitude > 0.000001f)
            {
                return;
            }

            _confirmed = true;
            Confirmed?.Invoke();
        }
    }
}
