using UnityEngine;

// 값의 순서는 씬의 cookingSounds 배열과 일치해야 한다.
internal enum CookingFoley
{
    Oven, Boil, Chop, Grill, Knead, ShapeDough, PourStock, Season, Rinse, PlateSalad, ThreadSkewer
}

public sealed class HungryGuestsEffects : MonoBehaviour
{
    public ParticleSystem crumbs;
    public AudioSource audioSource;
    public AudioClip eatingSound;
    public AudioClip breadBite;
    public AudioClip breadChew;
    public AudioClip soupSip;
    public AudioClip platePickup;
    public AudioClip plateDiscard;
    public AudioClip trashSound;
    public AudioSource cookingSource;
    public AudioClip[] cookingSounds;

    public void PlayCooking(int station)
    {
        if (cookingSource == null)
            return;
        if (station < 0 || cookingSounds == null || station >= cookingSounds.Length || cookingSounds[station] == null)
        {
            if (cookingSource.isPlaying)
                cookingSource.Stop();
            return;
        }
        var clip = cookingSounds[station];
        // 조리 중 매 프레임 호출되어도 같은 소리를 처음부터 다시 재생하지 않는다.
        if (cookingSource.isPlaying && cookingSource.clip == clip)
            return;
        cookingSource.clip = clip;
        cookingSource.Play();
    }

    public void Meal(Vector3 point, RestaurantFood food, bool firstBite)
    {
        Scatter(point, 9, .08f, new Color32(255, 220, 134, 255));
        var clip = food == RestaurantFood.Soup ? (firstBite ? soupSip : null) :
            (firstBite ? breadBite : breadChew);
        if (clip == null && firstBite && breadBite == null)
            clip = eatingSound;
        if (clip != null)
            audioSource.PlayOneShot(clip, food == RestaurantFood.Soup ? .32f : firstBite ? .5f : .38f);
    }

    public void Wood(Vector3 point)
    {
        Scatter(point, 19, .12f, new Color32(190, 120, 68, 255));
    }

    public void Plate(bool discard)
    {
        var clip = discard ? plateDiscard : platePickup;
        if (clip != null)
            audioSource.PlayOneShot(clip, discard ? .58f : .42f);
    }

    public void PlayTrash()
    {
        if (trashSound != null)
            audioSource.PlayOneShot(trashSound, .42f);
    }

    public void BreakPlate(Vector3 point)
    {
        Scatter(point, 12, .07f, new Color32(241, 227, 199, 255));
        Plate(true);
    }

    public void Spit(Vector3 point)
    {
        Scatter(point, 11, .08f, new Color32(175, 226, 130, 255));
    }

    private void Scatter(Vector3 point, int count, float size, Color color)
    {
        // 파티클 시스템은 월드 좌표로 설정되어 있어 음식이나 식탁의 위치를 그대로 사용한다.
        if (!crumbs.isPlaying)
            crumbs.Play();
        for (int index = 0; index < count; index++)
        {
            Vector2 spread = Random.insideUnitCircle;
            var crumb = new ParticleSystem.EmitParams();
            crumb.position = point + new Vector3(spread.x * .17f, .06f, spread.y * .17f);
            crumb.velocity = new Vector3(spread.x * 1.7f, Random.Range(.6f, 1.65f), spread.y * 1.7f);
            crumb.startSize = Random.Range(size * .45f, size);
            crumb.startLifetime = Random.Range(.32f, .65f);
            crumb.startColor = color * Random.Range(.8f, 1f);
            crumb.rotation = Random.Range(0f, 360f);
            crumbs.Emit(crumb, 1);
        }
    }
}
