using UnityEngine.SceneManagement;

namespace CepheArkasi.Oyun
{
    /// <summary>Sahne geçişi. Editörde sahnelerin Build Settings listesinde olması gerekmez; ortak proje ayarına dokunulmaz.</summary>
    public static class Sahne
    {
        public static void Ac(string ad)
        {
#if UNITY_EDITOR
            string y = "Assets/CepheArkasi/Sahneler/" + ad + ".unity";
            if (System.IO.File.Exists(y)) { UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(y, new LoadSceneParameters(LoadSceneMode.Single)); return; }
#endif
            SceneManager.LoadScene(ad);
        }
    }
}
