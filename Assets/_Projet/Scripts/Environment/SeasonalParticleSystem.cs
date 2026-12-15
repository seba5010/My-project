using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Environment
{
    /// <summary>
    /// Sistema de partículas estacionales (hojas, nieve, polen, etc.)
    /// </summary>
    public class SeasonalParticleSystem : MonoBehaviour
    {
        [Header("Configuración")]
        public SeasonSO season;
        public int particleCount = 20;

        private ParticleSystem particleSystem;

        public void Initialize(SeasonSO seasonData)
        {
            season = seasonData;
            if (season == null || season.seasonalParticles == null)
            {
                Destroy(gameObject);
                return;
            }

            // Crear o usar el prefab de partículas
            if (season.seasonalParticles != null)
            {
                var instance = Instantiate(season.seasonalParticles, transform);
                particleSystem = instance.GetComponent<ParticleSystem>();
            }
            else
            {
                // Crear sistema por defecto basado en la estación
                CreateDefaultParticleSystem();
            }

            if (particleSystem != null)
            {
                var main = particleSystem.main;
                main.maxParticles = particleCount;
                particleSystem.Play();
            }

            // Seguir a la cámara
            Camera mainCam = VillaDelChef.Core.MainCameraCache.Get();
            if (mainCam != null)
                transform.SetParent(mainCam.transform);
        }

        private void CreateDefaultParticleSystem()
        {
            var go = new GameObject("DefaultSeasonalParticles", typeof(ParticleSystem));
            go.transform.SetParent(transform);
            particleSystem = go.GetComponent<ParticleSystem>();

            var main = particleSystem.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particleSystem.emission;
            emission.rateOverTime = 8f;

            var shape = particleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 15f, 1f);
            shape.position = new Vector3(0f, 5f, 0f);

            var velocity = particleSystem.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

            // Configurar color según estación (se sobrescribirá en Initialize)
            var colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = true;
        }

        private void Update()
        {
            // Seguir a la cámara
            Camera mainCam = VillaDelChef.Core.MainCameraCache.Get();
            if (mainCam != null && transform.parent != mainCam.transform)
            {
                transform.SetParent(mainCam.transform);
                transform.localPosition = Vector3.zero;
            }
        }
    }
}