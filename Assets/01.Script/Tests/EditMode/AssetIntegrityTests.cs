using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 에셋 이동·이름 변경·삭제 뒤에 깨진 연결이 없는지 본다.
public class AssetIntegrityTests
{
    // 게임 에셋이 있는 폴더. ThirdParty는 외부 에셋이라 보지 않는다.
    private static readonly string[] AssetFolders =
        { "Assets/00.Scene", "Assets/02.Prefab", "Assets/03.Data", "Assets/04.Image", "Assets/05.Sound", "Assets/Resources" };

    private static readonly string[] SerializedExtensions = { ".unity", ".prefab", ".asset", ".mat", ".controller", ".anim" };

    private static readonly Regex GuidReference = new Regex(@"guid: ([0-9a-f]{32})");

    // 검사할 씬은 빌드 설정에서 읽는다(씬을 더해도 테스트를 고치지 않게).
    private static IEnumerable<string> Scenes() => EditorBuildSettings.scenes.Select(s => s.path);

    // 빌드 설정의 씬 순서: 메뉴 흐름 셋, 그 뒤에 프롤로그와 엔딩(CLAUDE.md 씬 흐름)
    private static readonly string[] SceneOrder =
    {
        CampaignProgress.MainSceneName, CampaignProgress.StageSelectSceneName, CampaignProgress.GameSceneName, CampaignProgress.PrologueSceneName,
        CampaignProgress.EndingSceneName
    };

    private static IEnumerable<string> SerializedFiles() =>
        AssetFolders.SelectMany(folder => Directory.GetFiles(SheetFiles.FullPath(folder), "*", SearchOption.AllDirectories)
                .Select(full => folder + full.Substring(SheetFiles.FullPath(folder).Length).Replace('\\', '/')))
            .Where(path => SerializedExtensions.Contains(Path.GetExtension(path)));

    [Test]
    public void 씬과_에셋이_가리키는_GUID는_모두_프로젝트에_있다()
    {
        List<string> broken = new List<string>();
        int files = 0;
        foreach (string path in SerializedFiles())
        {
            files++;
            foreach (string guid in GuidReference.Matches(File.ReadAllText(SheetFiles.FullPath(path)))
                         .Cast<Match>().Select(m => m.Groups[1].Value).Distinct())
            {
                if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid))) broken.Add($"{path} → {guid}");
            }
        }

        Assert.Greater(files, 0, "검사할 파일을 찾지 못했습니다.");
        Assert.IsEmpty(broken, "없는 에셋을 가리키는 연결:\n- " + string.Join("\n- ", broken));
    }

    [Test]
    public void 프리팹에_빠진_스크립트가_없다()
    {
        List<string> missing = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/02.Prefab" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0) missing.Add($"{path} / {child.name}");
            }
        }
        Assert.IsEmpty(missing, "빠진 스크립트:\n- " + string.Join("\n- ", missing));
    }

    [TestCaseSource(nameof(Scenes))]
    public void 씬에_빠진_스크립트가_없다(string scenePath)
    {
        // 지금 열린 씬을 바꾸지 않도록 이미 열려 있으면 그대로 보고, 아니면 덧붙여 열었다가 닫는다.
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            List<string> missing = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0) missing.Add(child.name);
            }
            Assert.IsEmpty(missing, "빠진 스크립트가 있는 오브젝트:\n- " + string.Join("\n- ", missing));
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void GameAssets의_모든_칸이_연결돼_있다()
    {
        GameAssets assets = Resources.Load<GameAssets>("GameAssets");
        Assert.IsNotNull(assets, "Resources/GameAssets가 없습니다.");

        List<string> empty = new List<string>();
        int checkedCount = 0;
        SerializedProperty property = new SerializedObject(assets).GetIterator();
        while (property.Next(true))
        {
            // m_으로 시작하는 칸(m_Script, m_PrefabAsset 등)은 유니티가 붙이는 숨은 칸이다.
            if (property.propertyType != SerializedPropertyType.ObjectReference || property.propertyPath.StartsWith("m_")) continue;
            checkedCount++;
            if (property.objectReferenceValue == null) empty.Add(property.propertyPath);
        }
        Assert.Greater(checkedCount, 0, "검사할 칸을 찾지 못했습니다.");
        Assert.IsEmpty(empty, "비어 있는 칸: " + string.Join(", ", empty));
    }

    [Test]
    public void Resources_루트에는_GameAssets_하나만_둔다()
    {
        string[] files = Directory.GetFiles(SheetFiles.FullPath("Assets/Resources"))
            .Where(f => !f.EndsWith(".meta")).Select(Path.GetFileName).ToArray();
        CollectionAssert.AreEqual(new[] { "GameAssets.asset" }, files);
    }

    [Test]
    public void 빌드_설정의_씬은_모두_켜져_있고_씬_흐름_순서다()
    {
        EditorBuildSettingsScene[] build = EditorBuildSettings.scenes;
        CollectionAssert.IsEmpty(build.Where(s => !s.enabled).Select(s => s.path), "꺼진 씬");
        CollectionAssert.AreEqual(SceneOrder, build.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray());
    }
}
