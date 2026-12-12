using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using LootSort;
using Stage = LootSort.Stage;

public static class BuildLootSort
{
    const string Root = "Assets/LootSort/";
    static Color Paint(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.white;
    static RectTransform Box(string name, Transform parent, int w, int h, int x = 0, int y = 0)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,y);
        return r;
    }
    static T Add<T>(Transform r) where T : Component => r.gameObject.AddComponent<T>();
    static Image Panel(Transform t, string color)
    {
        var image = Add<Image>(t);
        image.color = Paint(color);
        return image;
    }
    static TMPro.TMP_Text Label(Transform parent, string text, int w, int h, int size, int x, int y)
    {
        var label = Add<TMPro.TextMeshProUGUI>(Box("Label",parent,w,h,x,y));
        label.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(Root+"Fonts/Nostaldot.asset");
        label.fontSize = size == 18 ? 12 : 48;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.alignment = TMPro.TextAlignmentOptions.Midline;
        label.color = Paint("FFF1C0");
        label.raycastTarget = false;
        label.text = text;
        return label;
    }
    static GameObject Save(Transform t)
    {
        var asset = PrefabUtility.SaveAsPrefabAsset(t.gameObject, Root + "Prefabs/" + t.name + ".prefab");
        Object.DestroyImmediate(t.gameObject);
        return asset;
    }
    static GameObject Place(GameObject prefab, Transform parent)
        => (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    static Sprite Icon(string name)
    {
        var path = AssetDatabase.GetAllAssetPaths().FirstOrDefault(p => p.StartsWith("Assets/Cainos/") && p.EndsWith("/" + name + ".png"));
        return path == null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static StageTable Data()
    {
        var names = new[]{"Herb","Apple","Bread","Red Potion","Blue Potion","Shield","Sword","Staff","Ring","Gem"};
        var icons = new[]{"Herb","Apple","Bread","Red Potion","Blue Potion","Iron Shield","Iron Sword","Wooden Staff","Ring","Cut Ruby"};
        var prices = new[]{10,15,20,30,40,60,80,100,120,150};
        var table = ScriptableObject.CreateInstance<StageTable>();
        table.catalog = new LootItem[names.Length];
        const string herb = Root + "Art/Herb.png";
        AssetDatabase.CopyAsset("Assets/Larchrow/Tiles/herb_bundle.png", herb);
        var importer = (TextureImporter)AssetImporter.GetAtPath(herb);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();
        for (int i=0;i<names.Length;i++)
        {
            var item = table.catalog[i] = ScriptableObject.CreateInstance<LootItem>();
            item.englishName = names[i];
            item.japaneseName = new[]{"薬草","りんご","パン","ポーション（赤）","ポーション（青）","盾","剣","杖","指輪","宝石"}[i];
            item.sellPrice = prices[i];
            item.available = i < 5;
            item.icon = i == 0 ? AssetDatabase.LoadAssetAtPath<Sprite>(herb) : Icon(icons[i]);
            AssetDatabase.CreateAsset(item,Root + "Data/" + names[i] + ".asset");
        }
        Stage Row(int types,int shelves,int counter,int layers=1,int layeredSlots=0) =>
            new Stage{types=types,shelves=shelves,counter=counter,counterMoves=counter*3,empty=3,layers=layers,layeredSlots=layeredSlots};
        table.stages = new[]{Row(3,4,3),Row(4,5,6),Row(5,6,6),Row(5,6,9,2,6),Row(6,7,9,2,12),Row(6,7,12,2)};
        AssetDatabase.CreateAsset(table,Root+"Data/Stages.asset");
        return table;
    }
    static GridLayoutGroup Grid(Transform t,int columns,int width,int height,int gapX,int gapY)
    {
        var g = Add<GridLayoutGroup>(t);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = columns;
        g.childAlignment = TextAnchor.MiddleCenter;
        g.cellSize = new Vector2(width,height);
        g.spacing = new Vector2(gapX,gapY);
        return g;
    }
    public static string Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Root+"Scenes/LootSort.unity") || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            return "Skipped: existing scene or unsaved edits";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var data = Data();
        var item = Box("ItemPrefab",null,112,116);
        var view = Add<ItemView>(item);
        view.icon = Panel(Box("Icon",item,80,80,0,13),"FFFFFF");
        view.icon.preserveAspect = true;
        view.icon.raycastTarget = false;
        view.label = Label(item,"",110,24,18,0,-41);
        view.Show(data.catalog[1]);
        var itemAsset = Save(item);

        var slot = Box("SlotPrefab",null,112,116);
        var cell = Add<SlotView>(slot);
        cell.background = Panel(slot,"422835");
        cell.content = Place(itemAsset,slot).GetComponent<ItemView>();
        cell.content.Show(null);
        PrefabUtility.RecordPrefabInstancePropertyModifications(cell.content);
        var slotAsset = Save(slot);

        var shelf = Box("ShelfPrefab",null,408,152);
        Panel(shelf,"96502F");
        Grid(shelf,3,116,120,12,0);
        for(int i=0;i<3;i++) Place(slotAsset,shelf);
        var shelfAsset = Save(shelf);

        var counter = Box("CounterPrefab",null,864,400,0,-440);
        Panel(counter,"713B29");
        Grid(counter,6,118,120,14,12);
        var counterAsset = Save(counter);
        var bar = Box("TopBarPrefab",null,900,152,0,720);
        Panel(bar,"492932");
        var hud = Add<Hud>(bar);
        Panel(Box("Coin",bar,68,68,-348),"FFFFFF").sprite = Icon("Golden Coin");
        hud.gold = Label(bar,"0",270,80,48,-175,0);
        hud.stage = Label(bar,string.Format(UiText.Table.Get(TextKey.Stage,true),1),350,80,48,210,0);
        var barAsset = Save(bar);

        var root = Box("ShopPrefab",null,900,1600);
        var canvas = Add<Canvas>(root);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        var scaler = Add<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900,1600);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Add<GraphicRaycaster>(root);
        var cam = new GameObject("Camera",typeof(Camera)).GetComponent<Camera>();
        cam.transform.SetParent(root,false);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Paint("201721");
        cam.cullingMask = 0;
        var events = new GameObject("Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
        events.transform.SetParent(root,false);
        var board = Box("Shop",root,900,1600);
        var floor = Add<RawImage>(board);
        floor.raycastTarget = false;
        floor.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Larchrow/Tiles/floor_darkwood_0.png");
        floor.uvRect = new Rect(0,0,9,16);
        floor.color = Paint("AA9090");
        var shop = Add<Shop>(board);
        shop.table = data;
        shop.slotPrefab = slotAsset.GetComponent<SlotView>();
        shop.shelfPrefab = shelfAsset;
        shop.shelfArea = Grid(Box("Shelves",board,880,880,0,200),2,408,180,28,28);
        shop.counter = Place(counterAsset,board).GetComponent<GridLayoutGroup>();
        shop.hud = Place(barAsset,board).GetComponent<Hud>();
        var panel = Box("Result",board,640,180);
        var bg = Panel(panel,"FFFFFF");
        bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/TextBTN_Big.png");
        shop.result = Add<Button>(panel);
        shop.result.targetGraphic = bg;
        Label(panel,UiText.Table.Get(TextKey.Clear,true),590,104,42,0,0);
        panel.gameObject.SetActive(false);
        var screen = Save(root);
        PrefabUtility.InstantiatePrefab(screen);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene,Root+"Scenes/LootSort.unity")) return "Save failed";
        return scene.path + " icons: " + data.catalog.Count(i=>i.icon);
    }
}
