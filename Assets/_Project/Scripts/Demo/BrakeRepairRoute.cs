using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SkillForge.Demo
{
    public sealed class BrakeRepairRoute : MonoBehaviour
    {
        private const float BoltHandReach = 0.35f;
        private const float CaliperWorkReach = 1.05f;

        [SerializeField] private XRGrabInteractable _wrench;
        [SerializeField] private Transform _wrenchTip;
        [SerializeField] private SphereCollider _boltContact;
        [SerializeField] private XRInputModalityManager _inputRig;
        [SerializeField] private Transform _caliperWorkPoint;
        [SerializeField] private XRGrabInteractable _oldPads;
        [SerializeField] private XRGrabInteractable _newPads;
        [SerializeField] private XRSocketInteractor _usedPadsTray;
        [SerializeField] private XRSocketInteractor _padMount;
        [SerializeField] private GameObject[] _installedPads;

        public event Action Confirmed;

        // Must match stepId in the BrakePadReplacement step assets.
        public const string LoosenBolts = "loosen_bolts";
        public const string RemoveCaliper = "remove_caliper";
        public const string RemoveBrakePads = "remove_brake_pads";
        public const string InstallBrakePads = "install_brake_pads";
        public const string InstallCaliper = "install_caliper";
        public const string TightenBolts = "tighten_bolts";

        private bool IsBoltStep => _stepId == LoosenBolts || _stepId == TightenBolts;
        private bool IsCaliperStep => _stepId == RemoveCaliper || _stepId == InstallCaliper;
        private bool IsRemovingPads => _stepId == RemoveBrakePads;
        private bool IsInstallingPads => _stepId == InstallBrakePads;

        private string _stepId;
        private bool _confirmed;

        private void OnEnable()
        {
            _wrench.activated.AddListener(OnWrenchActivated);
            _usedPadsTray.selectEntered.AddListener(OnOldPadsPlaced);
            _padMount.selectEntered.AddListener(OnNewPadsPlaced);
        }

        private void OnDisable()
        {
            _wrench.activated.RemoveListener(OnWrenchActivated);
            _usedPadsTray.selectEntered.RemoveListener(OnOldPadsPlaced);
            _padMount.selectEntered.RemoveListener(OnNewPadsPlaced);
        }

        public void SetStep(string stepId)
        {
            if (_stepId != stepId)
            {
                _stepId = stepId;
                _confirmed = false;
            }

            var oldPadsInTray = _usedPadsTray.hasSelection;
            _oldPads.gameObject.SetActive(IsRemovingPads || oldPadsInTray);
            _usedPadsTray.socketActive = IsRemovingPads || oldPadsInTray;
            _newPads.gameObject.SetActive(IsInstallingPads);
            _padMount.socketActive = IsInstallingPads;

            if (IsRemovingPads)
            {
                foreach (var part in _installedPads)
                {
                    part.SetActive(false);
                }
            }
        }

        public bool AllowsShortcut(Camera playerCamera)
        {
            if (IsBoltStep || IsRemovingPads || IsInstallingPads)
            {
                return false;
            }

            if (!IsCaliperStep)
            {
                return true;
            }

            if (playerCamera == null)
            {
                return false;
            }

            var offset = playerCamera.transform.position - _caliperWorkPoint.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= CaliperWorkReach * CaliperWorkReach;
        }

        public Transform GetGuideTarget(out string label)
        {
            if (IsBoltStep && !_wrench.isSelected)
            {
                label = "Возьмите ключ";
                return _wrench.transform;
            }

            if (IsRemovingPads)
            {
                label = _oldPads.isSelected ? "Лоток для старых колодок" : "Возьмите старые колодки";
                return _oldPads.isSelected ? _usedPadsTray.transform : _oldPads.transform;
            }

            if (IsInstallingPads)
            {
                label = _newPads.isSelected ? "Место установки колодок" : "Возьмите новые колодки";
                return _newPads.isSelected ? _padMount.transform : _newPads.transform;
            }

            label = null;
            return null;
        }

        private void Update()
        {
            if (!IsBoltStep || _confirmed || !_wrench.isSelected)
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
            if (!IsBoltStep || _confirmed || !_wrench.isSelected)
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
            if ((tip - closestPoint).sqrMagnitude <= 0.000001f)
            {
                Confirm();
            }
        }

        private void OnOldPadsPlaced(SelectEnterEventArgs args)
        {
            if (IsRemovingPads && ReferenceEquals(args.interactableObject, _oldPads))
            {
                _oldPads.interactionLayers = _usedPadsTray.interactionLayers;
                Confirm();
            }
        }

        private void OnNewPadsPlaced(SelectEnterEventArgs args)
        {
            if (IsInstallingPads && ReferenceEquals(args.interactableObject, _newPads))
            {
                _newPads.interactionLayers = _padMount.interactionLayers;
                Confirm();
            }
        }

        private void Confirm()
        {
            if (_confirmed)
            {
                return;
            }

            _confirmed = true;
            Confirmed?.Invoke();
        }
    }
}
