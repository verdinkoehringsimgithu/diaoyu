using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan.Mocap
{
    /// <summary>
    /// 拆包男女钓手模块化穿搭切换组件，避免多套头部/上衣/涉水裤同时激活穿模，支持一键换装。
    /// </summary>
    public class MocapOutfitPreset : MonoBehaviour
    {
        public enum GenderType { Male, Female }
        public GenderType gender = GenderType.Male;
        [Range(0, 3)] public int presetIndex = 0;

        static readonly string[][] MalePresets = new[]
        {
            // 0: 路亚战术马甲套装（棒球帽+墨镜+长袖+路亚马甲+长裤+背包）
            new[] {
                "Male_BallCap_01", "Male_SunGlasses_01",
                "Male_Ch_01_Head", "Male_Ch_01_Eye_L", "Male_Ch_01_Eye_R", "Male_Ch_01_Teeth",
                "Male_Ch_01_Hair2", "Male_Ch_01_Hand",
                "Male_Long_Shirt_001", "Male_Fly_Fishing_vest_01",
                "Male_Pants_01", "Male_Ch_Shoe_003", "Male_Bagpack_01"
            },
            // 1: 户外冲锋衣涉水套装（渔夫帽+2号脸型+冲锋衣+涉水背带裤）
            new[] {
                "Male_Fly_Fishing_hat_01",
                "Male_Ch_02_Head", "Male_Ch_02_Eye_L", "Male_Ch_02_Eye_R", "Male_Ch_02_Teeth",
                "Male_Ch_02_Hand",
                "Male_Jacket_001", "Male_Wader_002", "Male_Ch_Shoe_003"
            },
            // 2: 清爽夏钓休闲套装（无帽发型+3号脸型+短袖+短裤+小腿皮肤+运动鞋）
            new[] {
                "Male_Ch_03_Head", "Male_Ch_03_Eye_L", "Male_Ch_03_Eye_R", "Male_Ch_03_Teeth",
                "Male_Ch_01_Hair", "Male_Ch_03_Hand", "Male_CH_03_Leg",
                "Male_Shirt_001", "Male_ShortPants_01", "Male_Ch_Shoe_003"
            },
            // 3: 溪流飞蝇钓全套（渔夫帽+墨镜+4号脸型+长袖+涉水连体裤+马甲）
            new[] {
                "Male_Fly_Fishing_hat_01", "Male_SunGlasses_01",
                "Male_Ch_04_Head", "Male_Ch_04_Eye_L", "Male_Ch_04_Eye_R", "Male_Ch_04_Teeth",
                "Male_Ch_04_Hair02", "Male_Ch_04_Hand",
                "Male_Long_Shirt_001", "Male_Wader_001", "Male_Fly_Fishing_vest_01", "Male_Ch_Shoe_003"
            }
        };

        static readonly string[][] FemalePresets = new[]
        {
            // 0: 渔夫帽路亚马甲套装
            new[] {
                "Female_FlyFishingHat_01",
                "Female_Ch_01_Head01", "Female_01_Eyeball_L", "Female_01_Eyeball_R", "Female_Ch_01_Teeth",
                "Female_Ch_01_Hair02", "Female_CH_01_hand01",
                "Female_L_Shirt_01", "Female_Fly_Fishing_vest_01",
                "Female_Pants_01", "Female_Shoe_01"
            },
            // 1: 棒球帽户外冲锋衣套装
            new[] {
                "Female_BallCap_01", "Female_SunGlasses_03",
                "Female_Ch_02_Head01", "Female_02_Eyeball_L", "Female_02_Eyeball_R", "Female_Ch_02_Teeth",
                "Female_Ch_02_Hair02", "Female_CH_02_hand01",
                "Female_Jacket_01", "Female_Pants_01", "Female_Shoe_01", "Female_Bagpack_01"
            },
            // 2: 夏钓轻装短袖套装
            new[] {
                "Female_Ch_01_Head01", "Female_01_Eyeball_L", "Female_01_Eyeball_R", "Female_Ch_01_Teeth",
                "Female_Ch_01_Hair01", "Female_CH_01_hand01", "Female_CH_01_Leg",
                "Female_T_Shirt_01", "Female_ShotPants_02", "Female_Shoe_01"
            },
            // 3: 溪流涉水背带裤套装
            new[] {
                "Female_FlyFishingHat_01",
                "Female_Ch_02_Head01", "Female_02_Eyeball_L", "Female_02_Eyeball_R", "Female_Ch_02_Teeth",
                "Female_Ch_02_Hair02", "Female_CH_02_hand01",
                "Female_L_Shirt_01", "Female_Wader_01", "Female_Shoe_01"
            }
        };

        public static readonly string[] PresetLabels =
        {
            "路亚战术马甲套", "户外冲锋衣套", "清爽夏钓短袖套", "溪流涉水专业套"
        };

        public void ApplyPreset(int index)
        {
            presetIndex = Mathf.Clamp(index, 0, 3);
            Transform graphics = transform.Find("Graphics");
            if (graphics == null) return;

            var table = gender == GenderType.Male ? MalePresets : FemalePresets;
            var activeSet = new HashSet<string>(table[presetIndex]);

            for (int i = 0; i < graphics.childCount; i++)
            {
                Transform child = graphics.GetChild(i);
                child.gameObject.SetActive(activeSet.Contains(child.name));
            }
        }

        [ContextMenu("应用当前穿搭预设")]
        public void ApplyCurrentPreset()
        {
            ApplyPreset(presetIndex);
        }
    }
}
