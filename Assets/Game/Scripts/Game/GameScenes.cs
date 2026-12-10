using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Ten cac scene: 1 scene menu (man hinh tieu de) + moi map 1 scene.
    /// Build Settings xep dung thu tu: Menu, Map1_Rung, Map2_CanCuBang, Map3_TramVuTru.
    /// </summary>
    public static class GameScenes
    {
        public const string Folder = "Assets/Scenes/";
        public const string Menu = "Menu";
        public static readonly string[] Maps = {
            "Map1_Rung", "Map2_Neon", "Map3_NuiBang", "Map4_CanCuBang", "Map5_PheTich", "Map6_SaoHoa", "Map7_TramVuTru",
        };

        public static string PathOf(string sceneName) => Folder + sceneName + ".unity";
    }

    /// <summary>Du lieu giu lai khi chuyen scene: diem, mang, map vua duoc goi tu scene truoc.</summary>
    public static class GameSession
    {
        public static readonly ScoreKeeper Score = new ScoreKeeper();

        /// <summary>Map ma scene truoc yeu cau (qua man / bat dau tu menu). -1 = mo thang scene map trong Editor.</summary>
        public static int PendingStage = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Score.Reset();
            PendingStage = -1;
        }
    }
}
