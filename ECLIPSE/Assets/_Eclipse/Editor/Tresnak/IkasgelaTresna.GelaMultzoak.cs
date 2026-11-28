using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A11.11: gelen nortasunerako atrezzo-multzoak (misioetan NarratibaMisioKargatzailea-k jartzen ditu, eszenak ukitu gabe): zerbitzari-lerroa,
    /// kontrol-postua (segurtasun-monitoreekin) eta mantentze-apalategiak. Jatorria aztarnaren erdian, atzealdea horman (Z lokal negatiboa),
    /// aurrealdea gelara (+Z). Kokapenak metadatuz neurtuta (A11GelaHutsunea: horma jarraitua, bolumen librea, ateetatik eta terminaletatik urrun).
    /// </summary>
    public static partial class IkasgelaTresna
    {
        internal const string ZerbitzariMultzoa = PiezaKarpeta + "/PF_A11_Multzoa_Zerbitzariak.prefab";
        internal const string KontrolMultzoa = PiezaKarpeta + "/PF_A11_Multzoa_KontrolPostua.prefab";
        internal const string MantentzeMultzoa = PiezaKarpeta + "/PF_A11_Multzoa_Mantentzea.prefab";
        private const string GelaMultzoBertsioa = "GelaMultzoak_v1";

        /// <summary>Hiru multzoak sortu edo eguneratu (bertsio-markaz idenpotenteak; atrezzoa prest egon behar du).</summary>
        internal static void GelaMultzoak(bool aplikatu, List<string> aldaketak, List<string> egiaztapenak)
        {
            foreach ((string bidea, System.Action<Transform, Dictionary<string, Material>> eraiki) in new (string, System.Action<Transform, Dictionary<string, Material>>)[]
                     {
                         (ZerbitzariMultzoa, ZerbitzariMultzoaEraiki), (KontrolMultzoa, KontrolMultzoaEraiki), (MantentzeMultzoa, MantentzeMultzoaEraiki),
                     })
            {
                if (BertsioaDu(bidea, GelaMultzoBertsioa))
                {
                    egiaztapenak.Add($"{bidea}: eguneratuta");
                    continue;
                }

                aldaketak.Add($"Aurrefabrikatua: {bidea} ({GelaMultzoBertsioa})");
                if (!aplikatu || !AtrezzoaPrest)
                {
                    continue;
                }

                Dictionary<string, Material> m = MaterialGuztiak(true, aldaketak);
                Scene aurrebista = EditorSceneManager.NewPreviewScene();
                try
                {
                    var erroa = new GameObject(System.IO.Path.GetFileNameWithoutExtension(bidea));
                    SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                    eraiki(erroa.transform, m);
                    new GameObject(GelaMultzoBertsioa) { tag = "EditorOnly" }.transform.SetParent(erroa.transform, false);
                    Gorde(erroa, bidea);
                    egiaztapenak.Add($"Gordeta: {bidea} ({erroa.GetComponentsInChildren<Renderer>(true).Length} errendatzaile)");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(aurrebista);
                }
            }
        }

        /// <summary>Zerbitzari-lerroa (2,6 × 1,15): lau armairu, kable-bideak eta hozte-hodiak; zoruko kable-babesa aurrean.</summary>
        private static void ZerbitzariMultzoaEraiki(Transform erroa, Dictionary<string, Material> m)
        {
            ZerbitzariGunea(erroa, new Vector3(0f, 0f, -0.0f), 0f, 4, true);
            KableBabesak(erroa, "KableBabesa", -1.3f, 1.3f, 0.95f);
        }

        /// <summary>Kontrol-postua (1,8 × 1,8): lanpostua horman (monitoreak hormara), segurtasun-sistemaren testuekin.</summary>
        private static void KontrolMultzoaEraiki(Transform erroa, Dictionary<string, Material> m)
        {
            const string Z = "<color=#40D9FF>";
            const string G = "<color=#FF6B5A>";
            const string S = "<color=#E6C07B>";
            const string A = "</color>";
            string[] testuak =
            {
                $"{Z}SEGURTASUNA · 1. SEKTOREA{A}\nAteak: 14 itxita · {G}2 blokeatuta{A}\nEsklusa ........ {G}ZIGILATUTA{A}\nProtokolo Zeroa  1. fasea {S}AKTIBO{A}\n"
                + $"                 2. fasea {G}BLOKEATUTA{A}",
                $"{Z}KAMERAK{A}\nK-04 2AG3 ............. {G}seinalerik ez{A}\nK-07 Biologia ......... {S}mugimendua!{A}\nK-09 Zerbitzariak ..... ados\nK-12 Energia-sarbidea . itxita",
            };
            int pantaila = 0;
            // Mahaiaren monitoreak -Z lokalean: hormara. Mahaia hormatik 0,46 m-ra (aztarnaren erdia 0,9 m-ra).
            IkasPostua(erroa, "KontrolPostua", new Vector3(0f, 0f, -0.44f), 0f, testuak, ref pantaila, 1307, true);
        }

        /// <summary>Mantentze-txokoa (2,4 × 0,7): bi apalategi (karpetak, tresna-kutxa, multimetroa) eta lurreko tresna-kutxa.</summary>
        private static void MantentzeMultzoaEraiki(Transform erroa, Dictionary<string, Material> m)
        {
            Apalategia(erroa, new Vector3(-0.62f, 0f, -0.04f), 0f);
            Apalategia(erroa, new Vector3(0.62f, 0f, -0.04f), 0f);
            Jarri("PF_PH_TresnaKutxa", erroa, new Vector3(0.1f, 0f, 0.55f), new Vector3(0f, 25f, 0f));
        }
    }
}
