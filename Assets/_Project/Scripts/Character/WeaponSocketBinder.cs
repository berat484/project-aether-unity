using ProjectAether.Progression;
using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Automatically locates HumanBodyBones.RightHand (or LeftHand for Bows) on the active
    /// Humanoid character model and attaches the equipped weapon prefab cleanly on party swaps.
    /// </summary>
    public class WeaponSocketBinder : MonoBehaviour
    {
        [SerializeField] private PartyManager _party;
        [SerializeField] private WeaponData _defaultWeapon;
        [SerializeField] private Vector3 _handLocalPosition = new(0f, 0.04f, 0.03f);
        [SerializeField] private Vector3 _handLocalEuler = new(90f, 0f, 0f);

        private GameObject _currentWeaponInstance;

        private void OnEnable()
        {
            if (_party != null)
            {
                _party.OnActiveMemberChanged += HandleActiveMemberChanged;
                if (_party.ActiveMember != null) HandleActiveMemberChanged(0, _party.ActiveMember);
            }
        }

        private void OnDisable()
        {
            if (_party != null) _party.OnActiveMemberChanged -= HandleActiveMemberChanged;
        }

        public void EquipWeaponOnActiveCharacter(WeaponData weaponData)
        {
            _defaultWeapon = weaponData;
            if (_party?.ActiveMember != null)
                AttachToMember(_party.ActiveMember);
        }

        private void HandleActiveMemberChanged(int _, PartyMemberState member) => AttachToMember(member);

        private void AttachToMember(PartyMemberState member)
        {
            if (_currentWeaponInstance != null)
            {
                Destroy(_currentWeaponInstance);
                _currentWeaponInstance = null;
            }

            if (member?.SpawnedModel == null || _defaultWeapon == null) return;

            var animator = member.SpawnedModel.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman) return;

            HumanBodyBones bone = member.Data != null && member.Data.Weapon == WeaponClass.Bow
                ? HumanBodyBones.LeftHand
                : HumanBodyBones.RightHand;

            Transform handTransform = animator.GetBoneTransform(bone);
            if (handTransform == null) return;

            Transform socket = handTransform.Find("WeaponSocket");
            if (socket == null)
            {
                var socketGo = new GameObject("WeaponSocket");
                socket = socketGo.transform;
                socket.SetParent(handTransform, false);
            }

            socket.localPosition = _handLocalPosition;
            socket.localEulerAngles = _handLocalEuler;

            if (_defaultWeapon.WeaponModelPrefab != null)
            {
                _currentWeaponInstance = Instantiate(_defaultWeapon.WeaponModelPrefab, socket);
                _currentWeaponInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            else
            {
                _currentWeaponInstance = CreatePlaceholderBlade(socket);
            }
        }

        private static GameObject CreatePlaceholderBlade(Transform socket)
        {
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "PlaceholderAnimeSword";
            Destroy(blade.GetComponent<Collider>());
            blade.transform.SetParent(socket, false);
            blade.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            blade.transform.localScale = new Vector3(0.06f, 1.1f, 0.14f);
            return blade;
        }
    }
}
