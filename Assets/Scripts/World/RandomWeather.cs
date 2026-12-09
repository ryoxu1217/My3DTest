using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class WeatherProbability
{
    public string weatherName;
    [Min(0f)] public float probability = 1f;
}

/// 一日の開始時に、確率で天気をランダムに選択
public class RandomWeather : MonoBehaviour
{
    [SerializeField] private DayManager dayManager;
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField] private List<WeatherProbability> weatherProbabilities = new List<WeatherProbability>();

    private void Awake()
    {
        if (dayManager == null) dayManager = FindObjectOfType<DayManager>();
        if (weatherManager == null) weatherManager = FindObjectOfType<WeatherManager>();
    }

    private void OnEnable()
    {
        if (dayManager != null) dayManager.DayStarted += ChooseWeatherForDay;
    }

    private void Start()
    {
        // 初日の天気を選ぶ
        ChooseWeatherForDay();
    }

    private void OnDisable()
    {
        if (dayManager != null) dayManager.DayStarted -= ChooseWeatherForDay;
    }

    public void ChooseWeatherForDay()
    {
        if (weatherManager == null)
        {
            Debug.LogWarning("RandamWeather: WeatherManager is not assigned or found.", this);
            return;
        }

        float totalWeight = 0f;
        foreach (WeatherProbability option in weatherProbabilities)
        {
            if (option != null && option.probability > 0f)
                totalWeight += option.probability;
        }

        if (totalWeight <= 0f)
        {
            Debug.LogWarning("RandamWeather: Set at least one weather probability above zero.", this);
            return;
        }

        float roll = UnityEngine.Random.value * totalWeight;
        foreach (WeatherProbability option in weatherProbabilities)
        {
            if (option == null || option.probability <= 0f) continue;
            roll -= option.probability;
            if (roll <= 0f)
            {
                weatherManager.SetWeatherByName(option.weatherName);
                return;
            }
        }

        // Random.value がちょうど 1 を返した場合
        for (int i = weatherProbabilities.Count - 1; i >= 0; i--)
        {
            WeatherProbability option = weatherProbabilities[i];
            if (option != null && option.probability > 0f)
            {
                weatherManager.SetWeatherByName(option.weatherName);
                return;
            }
        }
    }
}
