namespace Shal
{
    // Погода уровня. От неё зависит, как быстро Касым замерзает.
    public enum WeatherType
    {
        Calm,            // тихо: холод не растёт
        FogOrWind,       // туман или ветер, день
        NightOrBlizzard  // ночь или буран
    }
}
