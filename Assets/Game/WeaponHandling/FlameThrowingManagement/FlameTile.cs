using System;
using UnityEngine;

namespace Game.WeaponHandling.FlameThrowingManagement
{
    public class FlameTile : MonoBehaviour
    {
        private static string FireColorName = "_FireColor";
        [SerializeField] private AnimationCurve _burnCurve;
        [Min(0.1f)]
        [SerializeField] private float _modifyingSpeed = 10.0f;
        private Material _fireMaterial;
        private SpriteRenderer _renderer;
        private float _burnTime;
        private float _currentElapsedTime;
        private float _maxFirePercent;
        private Action _onMaxFireReached;
        private Color _currentColor = Color.white;
        private bool _hasSpread = false;

        public float BurnTime { get => _burnTime; }
        public float CurrentElapsedTime { get => _currentElapsedTime; }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void OnDestroy()
        {
            Destroy(_fireMaterial);
            _renderer.material = null;    
        }

        public void Setup(float burnTime, float maxFirePercent, AnimationCurve burnCurve, Material fireMaterial, Action OnMaxFireReached = null)
        {
            _burnTime = burnTime;
            if(_fireMaterial == null)
            {
                _fireMaterial = Material.Instantiate(fireMaterial);
                _renderer.material = _fireMaterial;
            }
            _maxFirePercent = maxFirePercent;
            _burnCurve.SetKeys(burnCurve.keys);
            _onMaxFireReached = OnMaxFireReached;
            _currentElapsedTime = 0.0f;
            _hasSpread = false;

            Color fireColor = _fireMaterial.GetColor(FireColorName);
            fireColor.a = 1.0f;

            _currentColor = fireColor;
            _fireMaterial.SetColor(FireColorName, fireColor);
        }

        public void ModifyFire(float timeToIncreasePercent)
        {
            _currentElapsedTime = Mathf.Max(0.0f, _currentElapsedTime + _currentElapsedTime * timeToIncreasePercent);
            float currentFirePercent = _currentElapsedTime / _burnTime;
            if(currentFirePercent > _maxFirePercent)
            {
                return;
            }

            Color fireColor = _fireMaterial.GetColor(FireColorName);
            
            Color newColor = fireColor;
            newColor.a = _burnCurve.Evaluate(currentFirePercent);

            _currentColor = Color.Lerp(fireColor, newColor, _modifyingSpeed * Time.deltaTime);

            _fireMaterial.SetColor(FireColorName, _currentColor);
        }

        public void UpdateFlame()
        {
            _currentElapsedTime += Time.deltaTime;
            float normalized = _currentElapsedTime / _burnTime;

            _currentColor = _fireMaterial.GetColor(FireColorName);
            _currentColor.a = _burnCurve.Evaluate(normalized);
            _fireMaterial.SetColor(FireColorName, _currentColor);

            if (!_hasSpread && _currentColor.a >= 0.9f)
            {
                _hasSpread = true;
                _onMaxFireReached?.Invoke();
            }
            
        }
    }
}
