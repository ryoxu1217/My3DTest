using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // 新Input System用

// 天候ごとの設定をまとめるクラス
[Serializable]
public class WeatherPreset
{
    public string weatherName = "Sunny"; // 天候名

    [Header("太陽光設定")]
    public Color lightColor = Color.white; // 太陽光の色
    public float lightIntensity = 1.0f;  // 太陽光の強さ

    [Header("フォグ設定")]
    public bool enableFog = false; // フォグを有効化するか
    public Color fogColor = Color.gray; // フォグの色
    public float fogDensity = 0.01f;

    [Header("パーティクル設定")]
    public ParticleSystem weatherParticle; // 該当するパーティクル（なければNone）
    public Vector3 particleOffset = Vector3.zero; // ターゲットからの相対位置オフセット（例: 雨なら上空に y = 15）
}

public class WeatherManager : MonoBehaviour
{
    [Header("パーティクル追従設定")]
    [Tooltip("パーティクルが追従するターゲット（未設定の場合はこのオブジェクト自身）")]
    [SerializeField] private Transform followTarget;

    [Header("遷移設定")]
    [Tooltip("天候が切り替わるまでの時間（秒）")]
    [SerializeField] private float transitionDuration = 2.0f;

    [Header("Fog Light Tint")]
    [Tooltip("太陽光の色をフォグ色に混ぜる割合")]
    [SerializeField, Range(0f, 1f)] private float fogLightColorBlend = 0.15f;
    [SerializeField] private Light directionalLight;

    [Header("天候一覧")]
    [SerializeField] private List<WeatherPreset> weatherPresets = new List<WeatherPreset>();

    [Header("InputSystem")]
    [Tooltip("天候を切り替えるキーやボタンをバインドしてください")]
    [SerializeField] private InputAction changeWeatherAction;

    private int currentWeatherIndex = 0;
    private Coroutine transitionCoroutine;
    private Color currentLightColor = Color.white;
    private float currentLightIntensity = 1f;
    private Color currentFogBaseColor = Color.gray;

    public Color CurrentLightColor => currentLightColor;
    public float CurrentLightIntensity => currentLightIntensity;

    private void Awake()
    {
        if (directionalLight == null)
            directionalLight = FindObjectOfType<Light>();
    }

    private void OnEnable()
    {
        changeWeatherAction.Enable();
        changeWeatherAction.performed += OnChangeWeatherPerformed;
    }

    private void OnDisable()
    {
        changeWeatherAction.performed -= OnChangeWeatherPerformed;
        changeWeatherAction.Disable();
    }

    private void Start()
    {
        if (weatherPresets.Count > 0)
        {
            ApplyWeatherImmediate(0);
        }
    }

    private void LateUpdate()
    {
        FollowTargetWithParticles();
        UpdateFogColor();
    }

    private void FollowTargetWithParticles()
    {
        Vector3 basePosition = followTarget != null ? followTarget.position : transform.position;

        foreach (var preset in weatherPresets)
        {
            if (preset.weatherParticle == null) continue;

            // 再生中のパーティクル、または余韻が残っているパーティクルをターゲットに追従させる
            if (preset.weatherParticle.isPlaying || preset.weatherParticle.particleCount > 0)
            {
                preset.weatherParticle.transform.position = basePosition + preset.particleOffset;
            }
        }
    }

    private void OnChangeWeatherPerformed(InputAction.CallbackContext context)
    {
        NextWeather();
    }

    public void NextWeather()
    {
        if (weatherPresets.Count == 0) return;

        currentWeatherIndex = (currentWeatherIndex + 1) % weatherPresets.Count;
        StartWeatherTransition(currentWeatherIndex);
    }

    public void SetWeatherByName(string name)
    {
        int index = weatherPresets.FindIndex(w => w.weatherName == name);
        if (index != -1)
        {
            currentWeatherIndex = index;
            StartWeatherTransition(currentWeatherIndex);
        }
        else
        {
            Debug.LogWarning($"天候 '{name}' がリストに見つかりません。");
        }
    }

    private void StartWeatherTransition(int targetIndex)
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        transitionCoroutine = StartCoroutine(TransitionWeatherRoutine(weatherPresets[targetIndex]));
    }

    private void ApplyWeatherImmediate(int index)
    {
        WeatherPreset preset = weatherPresets[index];

        currentLightColor = preset.lightColor;
        currentLightIntensity = preset.lightIntensity;

        RenderSettings.fog = preset.enableFog;
        if (preset.enableFog)
        {
            currentFogBaseColor = preset.fogColor;
            UpdateFogColor();
            RenderSettings.fogDensity = preset.fogDensity;
        }
        else
        {
            RenderSettings.fogDensity = 0f;
        }

        UpdateParticles(preset);
        FollowTargetWithParticles();
        Debug.Log($"天候を即時反映しました: {preset.weatherName}");
    }

    private IEnumerator TransitionWeatherRoutine(WeatherPreset target)
    {
        UpdateParticles(target);

        Color startLightColor = currentLightColor;
        float startLightIntensity = currentLightIntensity;

        bool wasFogEnabled = RenderSettings.fog;
        Color startFogColor = currentFogBaseColor;
        float startFogDensity = wasFogEnabled ? RenderSettings.fogDensity : 0f;

        float targetFogDensity = target.enableFog ? target.fogDensity : 0f;
        Color targetFogColor = target.enableFog ? target.fogColor : startFogColor;

        if (target.enableFog)
        {
            RenderSettings.fog = true;
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, transitionDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            currentLightColor = Color.Lerp(startLightColor, target.lightColor, smoothT);
            currentLightIntensity = Mathf.Lerp(startLightIntensity, target.lightIntensity, smoothT);

            if (RenderSettings.fog)
            {
                currentFogBaseColor = Color.Lerp(startFogColor, targetFogColor, smoothT);
                UpdateFogColor();
                RenderSettings.fogDensity = Mathf.Lerp(startFogDensity, targetFogDensity, smoothT);
            }

            yield return null;
        }

        currentLightColor = target.lightColor;
        currentLightIntensity = target.lightIntensity;

        if (target.enableFog)
        {
            RenderSettings.fog = true;
            currentFogBaseColor = target.fogColor;
            UpdateFogColor();
            RenderSettings.fogDensity = target.fogDensity;
        }
        else
        {
            RenderSettings.fogDensity = 0f;
            RenderSettings.fog = false;
        }

        transitionCoroutine = null;
        Debug.Log($"天候を変更しました: {target.weatherName}");
    }

    private void UpdateFogColor()
    {
        if (!RenderSettings.fog) return;

        Color lightColor = directionalLight != null ? directionalLight.color : Color.white;
        RenderSettings.fogColor = Color.Lerp(currentFogBaseColor, lightColor, fogLightColorBlend);
    }

    private void UpdateParticles(WeatherPreset target)
    {
        foreach (var p in weatherPresets)
        {
            if (p.weatherParticle != null && p.weatherParticle != target.weatherParticle)
            {
                p.weatherParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        if (target.weatherParticle != null && !target.weatherParticle.isPlaying)
        {
            target.weatherParticle.Play();
        }
    }
}
