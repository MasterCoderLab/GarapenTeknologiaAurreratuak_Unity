using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.Npc
{
    /// <summary>
    /// A12.8: misio bakoitzeko soldadu aliatuak (eskolta), geometriaren arabera (gela-kaxak, informes/geometria_m2_m3.txt):
    /// - M2: sorgailuen aretoaren ondoan dagoen soldadu generikoa (elkarrizketarik gabea) eta beste bat; borroka bateratua aretoan.
    /// - M3: "azken soldaduak" J1 gurutzean; erreaktoreraino laguntzen dute eta azken borrokaren atarian eusten dute (borroka jokalariarena).
    /// Eszenak ez dira ukitzen (runtime-n sortuak). Aliatuen heriotzak ez du inoiz misioa blokeatzen.
    /// </summary>
    public static class MisioLagunak
    {
        private const string Aurrefab = "Npc/PF_Npc_Soldadua";

        /// <summary>Eskoltaren bizitza: Creep baten ~10 kolpe (24) edo soldadu ustel baten 8 (30): borroka batean laguntzeko adina, ez hilezkorra.</summary>
        public const float LagunBizitza = 260f;

        public static int Sortu(string eszena, Transform gurasoa)
        {
            LagunAhotsak.Berrezarri();
            switch (eszena)
            {
                case "Mision02_Energia":
                {
                    Vector3 aktibazioa = new Vector3(35.6f, 0f, 57f);
                    NpcKontrola a = Object.FindObjectsByType<NpcKontrola>(FindObjectsInactive.Exclude)
                        .Where(n => n.Rola == NpcRola.Soldadua && n.GetComponent<Narratiba.NpcElkarrizketa>() == null)
                        .OrderBy(n => Vector3.Distance(n.transform.position, aktibazioa)).FirstOrDefault(n => Vector3.Distance(n.transform.position, aktibazioa) < 30f);
                    // Oharra: sortzean soldadua bere hasiera-puntuan dago (gero lanpostura doa); kapitaina (narratiba) bere lekutik 6 m-ra esleitzen da (58, 79): ez dago gatazkarik.
                    int n2 = 0;
                    if (a != null)
                    {
                        Gehitu(a, "A", 1, aktibazioa, 9f, "batu_m2", null, null);
                        n2++;
                    }

                    NpcKontrola b = Berria(new Vector3(36.8f, 0f, 55.2f), 200f, gurasoa, "Npc_Soldadua_Laguna_B");
                    if (b != null)
                    {
                        Gehitu(b, "B", -1, aktibazioa, 9f, "batu_m2", null, null);
                        n2++;
                    }

                    Debug.Log($"ECL_NPC_LAGUNAK {eszena}: {n2}");
                    return n2;
                }

                case "Mision03_Erreaktorea":
                {
                    Vector3 aktibazioa = new Vector3(54.4f, 0f, 39.4f);
                    var geldi = new Bounds(new Vector3(104f, 2.5f, 56f), new Vector3(40f, 10f, 28f));
                    Vector3[] eutsi = { new Vector3(82f, 0f, 61.9f), new Vector3(106.9f, 0f, 40f) };
                    int n3 = 0;
                    NpcKontrola a = Berria(new Vector3(54.4f, 0f, 41.6f), 270f, gurasoa, "Npc_Soldadua_Azkena_A");
                    if (a != null)
                    {
                        Gehitu(a, "A", 1, aktibazioa, 8f, "batu_m3", geldi, eutsi);
                        n3++;
                    }

                    NpcKontrola b = Berria(new Vector3(53.2f, 0f, 37.6f), 270f, gurasoa, "Npc_Soldadua_Azkena_B");
                    if (b != null)
                    {
                        Gehitu(b, "B", -1, aktibazioa, 8f, "batu_m3", geldi, eutsi);
                        n3++;
                    }

                    Debug.Log($"ECL_NPC_LAGUNAK {eszena}: {n3}");
                    return n3;
                }

                default:
                    return 0;
            }
        }

        private static void Gehitu(NpcKontrola npc, string soldadua, int aldea, Vector3 aktibazioa, float erradioa, string batu, Bounds? geldi, Vector3[] eutsi)
        {
            NpcLaguna l = npc.GetComponent<NpcLaguna>() ?? npc.gameObject.AddComponent<NpcLaguna>();
            npc.BizitzaEzarri(LagunBizitza);
            l.Konfiguratu(npc, soldadua, aldea, aktibazioa, erradioa, batu, geldi, eutsi);
        }

        private static NpcKontrola Berria(Vector3 lekua, float yaw, Transform gurasoa, string izena)
        {
            GameObject a = Resources.Load<GameObject>(Aurrefab);
            if (a == null)
            {
                Debug.LogWarning($"ECL_NPC_LAGUNAK_OHARRA ez dago Resources/{Aurrefab}");
                return null;
            }

            if (NavMesh.SamplePosition(lekua, out NavMeshHit h, 2f, NavMesh.AllAreas))
            {
                lekua = h.position;
            }

            GameObject o = Object.Instantiate(a, lekua, Quaternion.Euler(0f, yaw, 0f), gurasoa);
            o.name = izena;
            NpcKontrola k = o.GetComponent<NpcKontrola>();
            k.KokapenaEzarri(null, new Transform[0]);
            return k;
        }
    }
}
