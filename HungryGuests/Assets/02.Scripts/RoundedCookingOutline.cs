using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class RoundedCookingOutline : MaskableGraphic
{
    private readonly List<Vector2> outer = new List<Vector2>(28);
    private readonly List<Vector2> inner = new List<Vector2>(28);
    private float progress;

    public void SetProgress(float value)
    {
        value = Mathf.Clamp01(value);
        if (Mathf.Approximately(progress, value))
            return;
        progress = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (progress <= 0f)
            return;

        Rect rect = rectTransform.rect;
        const float radius = 9f;
        const float stroke = 2.5f;
        // 한 쌍의 안쪽과 바깥쪽 윤곽 사이를 사각형으로 이어서 선 두께를 만든다.
        Trace(rect, radius, outer);
        Trace(Rect.MinMaxRect(rect.xMin + stroke, rect.yMin + stroke, rect.xMax - stroke, rect.yMax - stroke), radius - stroke, inner);
        float perimeter = 0f;
        for (int index = 1; index < outer.Count; index++)
            perimeter += Vector2.Distance(outer[index - 1], outer[index]);

        float remaining = progress * perimeter;
        for (int index = 1; index < outer.Count && remaining > 0f; index++)
        {
            float length = Vector2.Distance(outer[index - 1], outer[index]);
            // 마지막 구간은 남은 길이만큼만 그려 진행률과 보이는 선의 길이를 맞춘다.
            float fraction = Mathf.Clamp01(remaining / length);
            int start = mesh.currentVertCount;
            mesh.AddVert(outer[index - 1], color, Vector2.zero);
            mesh.AddVert(Vector2.Lerp(outer[index - 1], outer[index], fraction), color, Vector2.zero);
            mesh.AddVert(Vector2.Lerp(inner[index - 1], inner[index], fraction), color, Vector2.zero);
            mesh.AddVert(inner[index - 1], color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
            remaining -= length;
        }
    }

    private static void Trace(Rect rect, float radius, List<Vector2> points)
    {
        points.Clear();
        // 테두리는 위쪽 가운데에서 시계 방향으로 채워진다.
        points.Add(new Vector2(rect.center.x, rect.yMax));
        Arc(points, new Vector2(rect.xMax - radius, rect.yMax - radius), radius, 90f);
        Arc(points, new Vector2(rect.xMax - radius, rect.yMin + radius), radius, 0f);
        Arc(points, new Vector2(rect.xMin + radius, rect.yMin + radius), radius, -90f);
        Arc(points, new Vector2(rect.xMin + radius, rect.yMax - radius), radius, 180f);
        points.Add(points[0]);
    }

    private static void Arc(List<Vector2> points, Vector2 center, float radius, float firstAngle)
    {
        for (int point = 0; point <= 5; point++)
        {
            float angle = (firstAngle - point * 18f) * Mathf.Deg2Rad;
            points.Add(center + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
        }
    }
}
