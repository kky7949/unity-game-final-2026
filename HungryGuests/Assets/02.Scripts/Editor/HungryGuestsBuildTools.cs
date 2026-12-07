using System;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class HungryGuestsBuildTools
{
    internal const string TitlePath = "Assets/01.Scene/Title.unity";
    internal const string RestaurantPath = "Assets/01.Scene/HungryGuests.unity";
    internal const string KitchenPath = "Assets/01.Scene/Stage2Kitchen.unity";
    internal const string SetMenusPath = "Assets/01.Scene/Stage3SetMenus.unity";
    internal const string DinnerRushPath = "Assets/01.Scene/Stage4DinnerRush.unity";
    internal const string ExpandedKitchenPath = "Assets/01.Scene/Stage5ExpandedKitchen.unity";
    internal const string GrandDiningPath = "Assets/01.Scene/Stage6GrandDining.unity";
    internal const string FinalServicePath = "Assets/01.Scene/Stage7FinalService.unity";

    // 빌드와 씬 편집 도구가 이 배열을 공유한다. 0은 타이틀이며 이후 인덱스는 영업 날짜와 같다.
    internal static readonly string[] CampaignScenes =
        { TitlePath, RestaurantPath, KitchenPath, SetMenusPath, DinnerRushPath, ExpandedKitchenPath, GrandDiningPath, FinalServicePath };

    [MenuItem("Tools/HungryGuests/Build Windows")]
    private static void BuildWindows()
    {
        string output = Path.GetFullPath(Path.Combine("..", "Builds/HungryGuests/HungryGuests.exe"));
        BuildWindowsTo(output);
    }

    private static void BuildWindowsTo(string output)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string problem = BuildPipeline.BuildPlayer(CampaignScenes, output,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (!string.IsNullOrEmpty(problem) || !File.Exists(output))
            throw new IOException("Windows build failed. " + problem);
        // 배포본에도 포함해야 하는 글꼴 라이선스 고지문을 실행 파일 옆에 복사한다.
        string notices = Path.Combine(Path.GetDirectoryName(output), "Licenses");
        Directory.CreateDirectory(notices);
        foreach (string source in Directory.GetFiles("Assets/05.Licenses", "*.txt"))
            File.Copy(source, Path.Combine(notices, Path.GetFileName(source)), true);
        Debug.Log("Windows build saved to " + output);
    }
}
