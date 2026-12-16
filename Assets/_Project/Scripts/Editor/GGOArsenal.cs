using System;
using System.Globalization;
using System.IO;
using System.Linq;
using SwordArt.Economy;
using SwordArt.Inventory;
using SwordArt.Weapons;
using UnityEditor;
using UnityEngine;

namespace SwordArt.EditorTools
{
    internal static class GGOArsenal
    {
        private const string Table = "Tools/Blender/ggo_arsenal.csv";
        private const string ModelFolder = SceneBuilderUtils.Generated + "GGOArsenal/";
        private const string PrefabFolder = ProjectSetup.Root + "Prefabs/GGOArsenal";
        private const string DataFolder = ProjectSetup.Root + "ScriptableObjects/";
        private const string Icons = ProjectSetup.Root + "Art/Textures/GGOArsenal/";

        [MenuItem("SwordArt/Build/GGO Arsenal")]
        public static void Build()
        {
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DataFolder + "Items/ItemDatabase.asset");
            Install(database);
            AssetDatabase.SaveAssets();
        }

        public static void Install(ItemDatabase database)
        {
            Directory.CreateDirectory(PrefabFolder);
            AssetDatabase.Refresh();
            var lines = File.ReadAllLines(Table).Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
            foreach (var line in lines)
            {
                string[] row = line.Split(';');
                string key = row[0];
                string modelPath = ModelFolder + key + ".fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null) throw new InvalidOperationException("Missing model " + modelPath);
                var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                importer.SaveAndReimport();
                model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var type = Enum.Parse<WeaponType>(row[1]);
                var weapon = GetOrCreate<WeaponData>(DataFolder + "Weapons/W_GGO_" + key + ".asset");
                weapon.id = "weapon_ggo_" + key;
                weapon.itemType = ItemType.Weapon;
                weapon.displayName = row[2];
                weapon.description = row[3];
                weapon.weaponType = type;
                weapon.damage = Parse(row[4]);
                weapon.fireRate = Parse(row[5]);
                weapon.range = Parse(row[6]);
                weapon.spread = Parse(row[7]);
                weapon.magazineSize = int.Parse(row[8]);
                weapon.reloadTime = Parse(row[9]);
                weapon.mobility = Parse(row[10]);
                weapon.rarity = Enum.Parse<WeaponRarity>(row[12]);
                string style = row[13];
                weapon.pellets = int.Parse(row[14]);
                weapon.energy = style is "Energy" or "Photon";
                weapon.photonBlade = style == "Photon";
                weapon.automatic = type is WeaponType.AssaultRifle or WeaponType.LMG or WeaponType.SMG || style == "Auto";
                weapon.aimSpread = weapon.spread * (type == WeaponType.SniperRifle ? 0.03f : 0.27f);
                weapon.aimSpeed = type is WeaponType.SniperRifle or WeaponType.LMG ? 3.8f : 7f + (weapon.mobility - 1f) * 9f;
                weapon.hasScope = type == WeaponType.SniperRifle;
                weapon.aimFov = weapon.hasScope ? 19f : type == WeaponType.Pistol ? 57f : 50f;
                weapon.reserveMagazines = weapon.IsMelee ? 0 : type == WeaponType.LMG ? 3 : 4;
                weapon.recoil = weapon.IsMelee ? 0f : Mathf.Clamp(weapon.damage / 20f + (weapon.pellets - 1) * 0.34f, 0.42f, 6f);
                weapon.recoilHorizontal = weapon.recoil * 0.21f;
                weapon.headshotMultiplier = weapon.IsMelee || weapon.pellets > 1 ? 1.15f : 1.85f;
                weapon.soundPitch = Mathf.Clamp(1.38f - weapon.recoil * 0.12f, 0.69f, 1.35f);
                weapon.tracerColor = weapon.energy ? new Color(0.26f, 0.9f, 1f) : new Color(1f, 0.72f, 0.35f);
                weapon.accentColor = weapon.tracerColor;
                weapon.viewOffset = type == WeaponType.Pistol ? new Vector3(.17f, -.155f, .43f) :
                    weapon.IsMelee ? new Vector3(.27f, -.23f, .5f) : new Vector3(.22f, -.24f, .44f);
                weapon.aimOffset = new Vector3(0, -.146f, .30f);
                weapon.icon = ImportIcon(key);
                weapon.modelPrefab = SavePrefab(key, model, out var muzzle);
                weapon.muzzleLocalPosition = muzzle;
                EditorUtility.SetDirty(weapon);

                var product = GetOrCreate<ShopItemData>(DataFolder + "Economy/Shop_GGO_" + key + ".asset");
                product.id = "shop_ggo_" + key;
                product.displayName = weapon.displayName;
                product.description = weapon.description;
                product.item = weapon;
                product.itemType = ItemType.Weapon;
                product.price = int.Parse(row[11]);
                database.items.RemoveAll(item => item == null || item.id == weapon.id);
                database.shopItems.RemoveAll(item => item == null || item.id == product.id);
                database.items.Add(weapon);
                database.shopItems.Add(product);
                EditorUtility.SetDirty(product);
            }
            EditorUtility.SetDirty(database);
            Debug.Log($"[GGO] Installed {lines.Length} weapons and shop products.");
        }

        private static Sprite ImportIcon(string key)
        {
            string path = Icons + key + ".png";
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject SavePrefab(string key, GameObject model, out Vector3 muzzle)
        {
            var root = new GameObject(key);
            try
            {
                var mesh = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                var emitter = mesh.GetComponentsInChildren<Transform>().FirstOrDefault(part => part.name == "Emitter");
                muzzle = emitter != null ? root.transform.InverseTransformPoint(emitter.position) : new Vector3(0, .04f, .55f);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "/" + key + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static float Parse(string value) => float.Parse(value, CultureInfo.InvariantCulture);

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
