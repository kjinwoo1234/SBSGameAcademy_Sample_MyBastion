using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bastion.Core
{
    /// <summary>촛불처럼 불꽃 크기와 빛의 세기를 조금씩 흔든다.</summary>
    public sealed class CandleFlicker : MonoBehaviour
    {
        [SerializeField] Transform flame;
        [SerializeField] Light2D flameLight;
        [SerializeField, Min(0f)] float speed = 6f;
        [SerializeField, Range(0f, 1f)] float amount = 0.2f;

        Vector3 baseScale;
        float baseIntensity;
        float seed;

        void Awake()
        {
            // 촛대마다 다르게 흔들리도록 시작점을 무작위로 정한다.
            seed = Random.value * 100f;
            if (flame != null)
                baseScale = flame.localScale;
            if (flameLight != null)
                baseIntensity = flameLight.intensity;
        }

        void Update()
        {
            float wave = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
            if (flame != null)
                flame.localScale = new Vector3(baseScale.x * (1f - wave * amount * 0.4f), baseScale.y * (1f + wave * amount), baseScale.z);
            if (flameLight != null)
                flameLight.intensity = baseIntensity * (1f + wave * amount);
        }
    }
}
