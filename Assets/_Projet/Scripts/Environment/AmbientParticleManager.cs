using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Managers;

namespace VillaDelChef.Environment
{
    /// <summary>
    /// Gestiona efectos de partículas ambientales (polvo, luciérnagas, polen, hojas, nieve ligera)
    /// sincronizado con WorldClockManager y estaciones.
    /// </summary>
    public class AmbientParticleManager : MonoBehaviour
    {
        public static AmbientParticleManager Instance { get; private set; }

        [Header("Prefabs de Partículas")]
        public GameObject dustMotesPrefab;       // Motes de polvo diurnos
        public GameObject firefliesPrefab;       // Luciérnagas nocturnas
        public GameObject pollenPrefab;          // Polen primaveral
        public GameObject fallingLeavesPrefab;   // Hojas otoñales
        public GameObject lightSnowPrefab;       // Nieve ligera invernal
        public GameObject heatShimmerPrefab;     // Espejismo de calor veraniego

        [Header("Configuración")]
        public float spawnRadius = 25f;
        public int maxParticlesDay = 50;
        public int maxParticlesNight = 30;
        public float particleLifetime = 15f;

        private ParticleSystem _dustSystem;
        private ParticleSystem _fireflySystem;
        private ParticleSystem _pollenSystem;
        private ParticleSystem _leavesSystem;
        private ParticleSystem _snowSystem;
        private ParticleSystem _heatSystem;

        private float _currentHour = 9f;
        private int _currentMonth = 1;
        private bool _systemsInitialized = false;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            InitializeParticleSystems();
        }

        private void Start()
        {
            if (WorldClockManager.Instance != null)
            {
                _currentHour = WorldClockManager.Instance.CurrentHour;
                _currentMonth = WorldClockManager.Instance.CurrentMonth;
            }
            UpdateParticleState();
        }

        private void Update()
        {
            if (WorldClockManager.Instance != null)
            {
                float newHour = WorldClockManager.Instance.CurrentHour + (WorldClockManager.Instance.CurrentMinute / 60f);
                int newMonth = WorldClockManager.Instance.CurrentMonth;

                if (Mathf.Abs(newHour - _currentHour) > 0.1f || newMonth != _currentMonth)
                {
                    _currentHour = newHour;
                    _currentMonth = newMonth;
                    UpdateParticleState();
                }
            }
        }

        private void InitializeParticleSystems()
        {
            // Sistema de motes de polvo (día)
            if (dustMotesPrefab != null)
            {
                var go = Instantiate(dustMotesPrefab, transform);
                go.name = "DustMotes_System";
                _dustSystem = go.GetComponent<ParticleSystem>();
            }
            else
            {
                _dustSystem = CreateDustMotesSystem();
            }

            // Sistema de luciérnagas (noche)
            if (firefliesPrefab != null)
            {
                var go = Instantiate(firefliesPrefab, transform);
                go.name = "Fireflies_System";
                _fireflySystem = go.GetComponent<ParticleSystem>();
            }
            else
            {
                _fireflySystem = CreateFirefliesSystem();
            }

            // Sistema de polen (primavera: sept-nov)
            if (pollenPrefab != null)
            {
                var go = Instantiate(pollenPrefab, transform);
                go.name = "Pollen_System";
                _pollenSystem = go.GetComponent<ParticleSystem>();
            }
            else
            {
                _pollenSystem = CreatePollenSystem();
            }

            // Sistema de hojas (otoño: mar-may)
            if (fallingLeavesPrefab != null)
            {
                var go = Instantiate(fallingLeavesPrefab, transform);
                go.name = "FallingLeaves_System";
                _leavesSystem = go.GetComponent<ParticleSystem>();
            }
            else
            {
                _leavesSystem = CreateLeavesSystem();
            }

            // Sistema de nieve ligera (invierno: jun-ago)
            if (lightSnowPrefab != null)
            {
                var go = Instantiate(lightSnowPrefab, transform);
                go.name = "LightSnow_System";
                _snowSystem = go.GetComponent<ParticleSystem>();
            }
            else
            {
                _snowSystem = CreateSnowSystem();
            }

            // Sistema de calor (verano: dic-feb)
            if (heatShimmerPrefab != null)
            {
                var go = Instantiate(heatShimmerPrefab, transform);
                go.name = "HeatShimmer_System";
                _heatSystem = go.GetComponent<ParticleSystem>();
            }
            else
            {
                _heatSystem = CreateHeatShimmerSystem();
            }

            _systemsInitialized = true;
        }

        private ParticleSystem CreateDustMotesSystem()
        {
            var go = new GameObject("DustMotes_System", typeof(ParticleSystem));
            go.transform.SetParent(transform);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.85f, 0.3f),
                new Color(1f, 0.9f, 0.7f, 0.1f)
            );
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 15f, 1f);
            shape.position = new Vector3(0f, 5f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

            return ps;
        }

        private ParticleSystem CreateFirefliesSystem()
        {
            var go = new GameObject("Fireflies_System", typeof(ParticleSystem));
            go.transform.SetParent(transform);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.3f, 0.8f),
                new Color(1f, 0.7f, 0.1f, 0.4f)
            );
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(40f, 20f, 1f);
            shape.position = new Vector3(0f, 3f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.5f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(1f, 0.95f, 0.3f, 0f), 0f),
                    new GradientColorKey(new Color(1f, 0.95f, 0.3f, 0.8f), 0.2f),
                    new GradientColorKey(new Color(1f, 0.7f, 0.1f, 0.8f), 0.7f),
                    new GradientColorKey(new Color(1f, 0.5f, 0f, 0f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.8f, 0.2f),
                    new GradientAlphaKey(0.8f, 0.7f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLife.color = gradient;

            return ps;
        }

        private ParticleSystem CreatePollenSystem()
        {
            var go = new GameObject("Pollen_System", typeof(ParticleSystem));
            go.transform.SetParent(transform);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.03f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.4f, 0.4f),
                new Color(1f, 0.85f, 0.2f, 0.2f)
            );
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 15f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(35f, 25f, 1f);
            shape.position = new Vector3(0f, 10f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.1f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);

            return ps;
        }

        private ParticleSystem CreateLeavesSystem()
        {
            var go = new GameObject("FallingLeaves_System", typeof(ParticleSystem));
            go.transform.SetParent(transform);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            var gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(0.7f, 0.4f, 0.15f), 0f),
                    new GradientColorKey(new Color(0.4f, 0.25f, 0.1f), 0.5f),
                    new GradientColorKey(new Color(0.9f, 0.55f, 0.2f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.7f, 0f),
                    new GradientAlphaKey(0.5f, 0.5f),
                    new GradientAlphaKey(0.6f, 1f)
                }
            );
            main.startColor = gradient;
            main.gravityModifier = 0.3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 3f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(40f, 1f, 1f);
            shape.position = new Vector3(0f, 18f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-1f, -0.3f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-90f, 90f);

            return ps;
        }

        private ParticleSystem CreateSnowSystem()
        {
            var go = new GameObject("LightSnow_System", typeof(ParticleSystem));
            go.transform.SetParent(transform);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 30f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            main.startColor = new Color(1f, 1f, 1f, 0.6f);
            main.gravityModifier = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(45f, 1f, 1f);
            shape.position = new Vector3(0f, 20f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-0.8f, -0.2f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

            return ps;
        }

        private ParticleSystem CreateHeatShimmerSystem()
        {
            var go = new GameObject("HeatShimmer_System", typeof(ParticleSystem));
            go.transform.SetParent(transform);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startColor = new Color(1f, 0.9f, 0.7f, 0.04f);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 4f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 8f, 1f);
            shape.position = new Vector3(0f, 0.5f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);

            return ps;
        }

        public void UpdateParticleState()
        {
            if (!_systemsInitialized) InitializeParticleSystems();

            bool isDay = _currentHour >= 6.5f && _currentHour < 20f;
            bool isNight = _currentHour >= 20f || _currentHour < 5.5f;
            bool isDawn = _currentHour >= 5.5f && _currentHour < 6.5f;
            bool isDusk = _currentHour >= 19f && _currentHour < 20f;

            // Estación actual (hemisferio sur)
            bool isSpring = _currentMonth >= 9 && _currentMonth <= 11;   // Sep-Nov
            bool isSummer = _currentMonth == 12 || _currentMonth <= 2;   // Dic-Feb
            bool isAutumn = _currentMonth >= 3 && _currentMonth <= 5;    // Mar-May
            bool isWinter = _currentMonth >= 6 && _currentMonth <= 8;    // Jun-Ago

            // Motes de polvo: día, especialmente mediodía
            SetEmission(_dustSystem, isDay && !isDusk ? 8f : 0f);

            // Luciérnagas: noche, máximo medianoche
            float fireflyRate = isNight ? Mathf.Lerp(2f, 8f, Mathf.InverseLerp(20f, 2f, _currentHour % 24f)) : 0f;
            SetEmission(_fireflySystem, fireflyRate);

            // Polen: primavera, día
            SetEmission(_pollenSystem, isSpring && isDay ? 15f : 0f);

            // Hojas: otoño, día
            SetEmission(_leavesSystem, isAutumn && isDay ? 4f : 0f);

            // Nieve: invierno, día/noche
            SetEmission(_snowSystem, isWinter ? 8f : 0f);

            // Espejismo de calor: verano, mediodía
            float heatRate = isSummer && _currentHour >= 11f && _currentHour <= 16f ? 4f : 0f;
            SetEmission(_heatSystem, heatRate);

            // Posicionar sistemas alrededor de la cámara
            if (Camera.main != null)
            {
                if (_dustSystem != null) _dustSystem.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y + 5f, 0f);
                if (_fireflySystem != null) _fireflySystem.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y + 3f, 0f);
                if (_pollenSystem != null) _pollenSystem.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y + 10f, 0f);
                if (_leavesSystem != null) _leavesSystem.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y + 18f, 0f);
                if (_snowSystem != null) _snowSystem.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y + 20f, 0f);
                if (_heatSystem != null) _heatSystem.transform.position = new Vector3(Camera.main.transform.position.x, Camera.main.transform.position.y + 1f, 0f);
            }
        }

        private void SetEmission(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var emission = ps.emission;
            emission.rateOverTime = rate;
        }

        public void SetCameraFollow(Camera cam)
        {
            // Los sistemas ya se posicionan en UpdateParticleState
        }
    }
}