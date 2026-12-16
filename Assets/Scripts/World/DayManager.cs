using UnityEngine;
using UnityEngine.InputSystem;
using System;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DayManager : MonoBehaviour
{
    [Header("Time of Day")]
    [SerializeField, Range(0f, 24f)] private float timeOfDay = 12f;
    [SerializeField, Min(0.1f)] private float dayLengthMinutes = 20f;
    [SerializeField] private bool advanceTimeAutomatically = true; // 時間が進むか

    [Header("Sunlight")]
    [SerializeField] private Light directionalLight;
    [SerializeField, Range(0f, 1f)] private float nightLightIntensity = 0.08f;
    [SerializeField] private Color nightLightColor = new Color(0.32f, 0.4f, 0.65f);
    [SerializeField] private Color dayLightColor = Color.white;
    [SerializeField] private Color dawnDuskLightColor = new Color(1f, 0.62f, 0.38f);
    [SerializeField] private WeatherManager weatherManager;

    [Header("Skybox")]
    [SerializeField] private Shader skyboxBlendShader;
    [SerializeField] private Material nightSkybox;
    [SerializeField] private Material daySkybox;
    private Material blendedSkybox;

    [Header("Bloom")]
    [SerializeField] private Volume postProcessVolume;
    [SerializeField, Min(0f)] private float nightBloomIntensity = 0.2f;
    [SerializeField, Min(0f)] private float dayBloomIntensity = 1f;

    private Bloom bloom;

    public float TimeOfDay => timeOfDay;
    public event Action DayStarted;

    private void Awake()
    {
        if (directionalLight == null)
            directionalLight = FindObjectOfType<Light>();
        if (weatherManager == null)
            weatherManager = FindObjectOfType<WeatherManager>();
        if (postProcessVolume == null)
            postProcessVolume = FindObjectOfType<Volume>();
        if (postProcessVolume != null && postProcessVolume.profile != null)
            postProcessVolume.profile.TryGet(out bloom);
        InitializeSkybox();
    }

    private void Update()
    {
        if (advanceTimeAutomatically)
        {
            float dayDurationSeconds = Mathf.Max(0.1f, dayLengthMinutes) * 60f;
            AdvanceTime(Time.deltaTime * 24f / dayDurationSeconds);
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.rightBracketKey.wasPressedThisFrame) AdvanceTime(1f);
            if (Keyboard.current.leftBracketKey.wasPressedThisFrame) AdvanceTime(-1f);
            if (Keyboard.current.pKey.wasPressedThisFrame) advanceTimeAutomatically = !advanceTimeAutomatically;
        }

        UpdateSun();
    }

    public void SetTimeOfDay(float hour)
    {
        timeOfDay = Mathf.Repeat(hour, 24f);
        UpdateSun();
    }

    public void AdvanceTime(float hours)
    {
        if (hours <= 0f)
        {
            SetTimeOfDay(timeOfDay + hours);
            return;
        }

        float totalTime = timeOfDay + hours;
        int daysPassed = Mathf.FloorToInt(totalTime / 24f);
        SetTimeOfDay(totalTime);
        for (int i = 0; i < daysPassed; i++)
            DayStarted?.Invoke();
    }

    public void SkipToNextDay(float morningHour = 6f)
    {
        float targetHour = Mathf.Repeat(morningHour, 24f);
        float hoursUntilNextDay = 24f - timeOfDay + targetHour;
        AdvanceTime(hoursUntilNextDay);
    }

    public void SetAutomaticTime(bool enabled)
    {
        advanceTimeAutomatically = enabled;
    }

    private void UpdateSun()
    {
        if (directionalLight == null) return;

        float sunHeight = Mathf.Sin((timeOfDay - 6f) * Mathf.PI / 12f);
        float daylight = Mathf.Clamp01(sunHeight);
        float warmFactor = 1f - Mathf.Clamp01(Mathf.Abs(timeOfDay - 6f) / 2f);
        warmFactor = Mathf.Max(warmFactor, 1f - Mathf.Clamp01(Mathf.Abs(timeOfDay - 18f) / 2f));

        directionalLight.transform.rotation = Quaternion.Euler((timeOfDay - 6f) * 15f, 170f, 0f);

        Color timeColor = Color.Lerp(nightLightColor, dayLightColor, daylight);
        timeColor = Color.Lerp(timeColor, dawnDuskLightColor, warmFactor);
        Color weatherColor = weatherManager != null ? weatherManager.CurrentLightColor : Color.white;
        float weatherIntensity = weatherManager != null ? weatherManager.CurrentLightIntensity : 1f;

        directionalLight.color = Color.Lerp(Color.black, timeColor * weatherColor, 0.15f + daylight * 0.85f);
        directionalLight.intensity = Mathf.Lerp(nightLightIntensity, 1f, daylight) * weatherIntensity;
        directionalLight.enabled = sunHeight > -0.2f || nightLightIntensity > 0f;

        if (bloom != null)
        {
            bloom.tint.overrideState = true;
            bloom.intensity.overrideState = true;
            bloom.tint.value = directionalLight.color;
            bloom.intensity.value = Mathf.Lerp(nightBloomIntensity, dayBloomIntensity, daylight);
        }

        UpdateSkybox(Mathf.SmoothStep(0f, 1f, daylight));
    }

    private void InitializeSkybox()
    {
        if (nightSkybox == null || daySkybox == null)
        {
            Debug.LogWarning("DayManager: Night Skybox と Day Skybox を設定してください。", this);
            return;
        }

        Shader shader = skyboxBlendShader != null ? skyboxBlendShader : Shader.Find("Skybox/DayNightPanoramicBlend");
        if (shader == null)
        {
            Debug.LogWarning("DayManager: Skybox/DayNightPanoramicBlend シェーダーが見つかりません。", this);
            return;
        }

        blendedSkybox = new Material(shader) { name = "Runtime Day Night Skybox" };
        CopySkyboxSettings(nightSkybox, "_NightTex", "_NightTint", "_NightExposure", "_NightRotation", "_NightTex_HDR");
        CopySkyboxSettings(daySkybox, "_DayTex", "_DayTint", "_DayExposure", "_DayRotation", "_DayTex_HDR");
        RenderSettings.skybox = blendedSkybox;
    }

    private void CopySkyboxSettings(Material source, string textureProperty, string tintProperty, string exposureProperty, string rotationProperty, string hdrProperty)
    {
        if (source.HasProperty("_Tex")) blendedSkybox.SetTexture(textureProperty, source.GetTexture("_Tex"));
        if (source.HasProperty("_Tex_HDR")) blendedSkybox.SetVector(hdrProperty, source.GetVector("_Tex_HDR"));
        if (source.HasProperty("_Tint")) blendedSkybox.SetColor(tintProperty, source.GetColor("_Tint"));
        if (source.HasProperty("_Exposure")) blendedSkybox.SetFloat(exposureProperty, source.GetFloat("_Exposure"));
        if (source.HasProperty("_Rotation")) blendedSkybox.SetFloat(rotationProperty, source.GetFloat("_Rotation"));
    }

    private void UpdateSkybox(float dayBlend)
    {
        if (blendedSkybox != null)
            blendedSkybox.SetFloat("_Blend", dayBlend);
    }

    private void OnDestroy()
    {
        if (blendedSkybox == null) return;
        if (RenderSettings.skybox == blendedSkybox)
            RenderSettings.skybox = nightSkybox;
        Destroy(blendedSkybox);
    }
}
