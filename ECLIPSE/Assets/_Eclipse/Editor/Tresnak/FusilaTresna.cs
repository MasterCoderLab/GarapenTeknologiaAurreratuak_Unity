using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Borroka;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A9: HypJo-ren bigarren arma — soldaduen "Sci-Fi AK Rifle gameready (Free)" fusila (Egor Likhachev, CC BY 4.0; a6_fusila.py-k egokitua,
    /// NpcTresna-k inportatua eta materiala). Resources/Borroka/PF_Fusila_Jokalaria sortzen du: eredua (heldulekua jatorrian, kanoia +Z),
    /// FBX-ko Muturra eta EskuEzkerra hutsuneak (ezkerreko eskuaren IK-a), efektuak BorrokaTresna.PistolaEfektuak-ekin (izpia, distira,
    /// txinpartak, audioa; kolore beroak) eta fusilaren soinu propioak (SoX). EMP pistolaren egitura bera: JokalariArma-k berdin erabiltzen ditu.
    /// Aurrebista / Aplikatu; idenpotentea. Marka: ECL_FUSILA_OK / _ERROR.
    /// </summary>
    public static class FusilaTresna
    {
        private const string Tresna = "FusilaTresna";
        private const string Marka = "ECL_FUSILA";
        internal const string Aurrefab = "Assets/Resources/Borroka/PF_Fusila_Jokalaria.prefab";
        private const string Fbx = "Assets/_Eclipse/Datuak/Npc/Fusila/SM_Fusila_Soldadua.fbx";
        private const string MaterialBidea = "Assets/_Eclipse/Datuak/Npc/Fusila/M_Fusila_Soldadua.mat";
        private const string DatuKarpeta = "Assets/_Eclipse/Datuak/Borroka";
        private const string AudioKarpeta = "Assets/_Eclipse/Audioa/Borroka";
        /// <summary>2: su-ahoko distira apalagoa (kapturetan HypJo laranja gehiegi argitzen zuen).</summary>
        private const string Bertsioa = "Bertsioa_2";

        /// <summary>Distira eta txinpartak: su-kolorea (EMP-aren zianaren ordez).</summary>
        private static readonly Color Kolorea = new Color(1f, 0.72f, 0.38f);

        [MenuItem("ECLIPSE/Borroka/Jokalariaren fusila: aurrebista")]
        private static void MenuAurrebista() => Exekutatu(false);

        [MenuItem("ECLIPSE/Borroka/Jokalariaren fusila: aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "PF_Fusila_Jokalaria sortu edo eguneratu? (soldaduen fusila eta haren materiala ez dira aldatzen)", "Aplikatu", "Utzi"))
            {
                Exekutatu(true);
            }
        }

        public static void BatchFusila()
        {
            EditorApplication.Exit(Exekutatu(Environment.GetCommandLineArgs().Contains("-eclipseAplikatu")) ? 0 : 1);
        }

        private static bool Exekutatu(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", Aurrefab, "Jokalariaren fusila (A9)");
            try
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx) ?? throw new FileNotFoundException($"Ez dago {Fbx} (NpcTresna aplikatu)");
                var materiala = AssetDatabase.LoadAssetAtPath<Material>(MaterialBidea) ?? throw new FileNotFoundException($"Ez dago {MaterialBidea} (NpcTresna aplikatu)");
                egiaztapenak.Add($"Eredua: {Fbx}; materiala: {MaterialBidea} (CC BY 4.0, LICENSES/ThirdParty.md §3 quinquies)");

                Material izpia = BorrokaTresna.PartikulaMateriala("M_Fusila_Izpia", new Color(1f, 0.78f, 0.42f, 0.85f), true, aplikatu, aldaketak, testurarekin: false);
                Material txinpartak = BorrokaTresna.PartikulaMateriala("M_Fusila_Txinpartak", new Color(1f, 0.8f, 0.5f, 1f), true, aplikatu, aldaketak);
                var soinuak = new Dictionary<string, AudioClip>
                {
                    ["SFX_Emp_Tiroa"] = Soinua("SFX_Fusila_Tiroa"),
                    ["SFX_Emp_Hutsik"] = Soinua("SFX_Fusila_Hutsik"),
                    ["SFX_Emp_Birkarga"] = Soinua("SFX_Fusila_Birkarga"),
                    ["SFX_Inpaktua"] = Soinua("SFX_Inpaktua"),
                };

                AurrefabrikatuaPrestatu(fbx, materiala, izpia, txinpartak, soinuak, aplikatu, aldaketak, egiaztapenak);
                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return true;
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Aldaketak (errorearen aurretik)", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituErrorearekin(salbuespena.ToString());
                return false;
            }
        }

        private static AudioClip Soinua(string izena) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioKarpeta}/{izena}.wav") ?? throw new FileNotFoundException($"Soinua falta da: {AudioKarpeta}/{izena}.wav");

        private static bool Zuzena(GameObject dagoena, Material materiala)
        {
            if (dagoena == null || dagoena.GetComponent<EmpPistolaBisuala>() == null || dagoena.transform.Find(Bertsioa) == null)
            {
                return false;
            }

            Transform[] guztiak = dagoena.GetComponentsInChildren<Transform>(true);
            return guztiak.Any(t => t.name == "EskuEzkerra") && guztiak.Any(t => t.name == "Mutura")
                   && dagoena.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).All(m => m == materiala);
        }

        private static void AurrefabrikatuaPrestatu(GameObject fbx, Material materiala, Material izpia, Material txinpartak, Dictionary<string, AudioClip> soinuak, bool aplikatu,
            List<string> aldaketak, List<string> egiaztapenak)
        {
            var dagoena = AssetDatabase.LoadAssetAtPath<GameObject>(Aurrefab);
            if (Zuzena(dagoena, materiala))
            {
                egiaztapenak.Add($"Aurrefabrikatua zuzena: {Aurrefab}");
                return;
            }

            aldaketak.Add($"Aurrefabrikatua {(dagoena == null ? "berria" : "berreraikia")}: {Aurrefab}");
            if (!aplikatu)
            {
                return;
            }

            Scene aurrebista = EditorSceneManager.NewPreviewScene();
            try
            {
                var erroa = new GameObject("PF_Fusila_Jokalaria");
                SceneManager.MoveGameObjectToScene(erroa, aurrebista);
                var eredua = (GameObject)PrefabUtility.InstantiatePrefab(fbx, aurrebista);
                eredua.name = "Eredua";
                eredua.transform.SetParent(erroa.transform, false);

                // Markoa FBX-ko hutsuneetatik (a6_fusila.py): Heldulekua jatorrian, Muturra +Z-n. Bestela, errorea (ez asmatu).
                Transform Hutsunea(string izena) => eredua.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == izena)
                                                    ?? throw new InvalidOperationException($"FBX-ak ez du '{izena}' hutsunerik");
                Transform heldulekua = Hutsunea("Heldulekua");
                Transform muturHutsa = Hutsunea("Muturra");
                Transform eskuEzkerra = Hutsunea("EskuEzkerra");
                eredua.transform.localPosition = -erroa.transform.InverseTransformPoint(heldulekua.position);
                Vector3 mutur = erroa.transform.InverseTransformPoint(muturHutsa.position);
                Vector3 esku = erroa.transform.InverseTransformPoint(eskuEzkerra.position);
                if (mutur.z < 0.3f || Mathf.Abs(mutur.x) > 0.01f || esku.z < 0.15f || esku.z > mutur.z)
                {
                    throw new InvalidOperationException($"Hutsuneak ez daude espero den lekuan: muturra {mutur}, ezkerreko eskua {esku}");
                }

                foreach (MeshRenderer r in eredua.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.sharedMaterials = Enumerable.Repeat(materiala, r.sharedMaterials.Length).ToArray();
                }

                EmpPistolaBisuala bisuala = BorrokaTresna.PistolaEfektuak(erroa, mutur + Vector3.forward * 0.01f, izpia, txinpartak, soinuak, Kolorea);
                // Fusilaren izpia: meheagoa eta laburragoa (trazadorea); distira handiagoa (su-ahoa).
                LineRenderer lerroa = erroa.GetComponentsInChildren<LineRenderer>(true).First();
                lerroa.startWidth = 0.02f;
                lerroa.endWidth = 0.006f;
                Light distira = erroa.GetComponentsInChildren<Light>(true).First();
                distira.range = 5f;
                distira.intensity = 3f;
                AudioSource audioa = erroa.GetComponent<AudioSource>();
                audioa.volume = 0.75f;
                new GameObject(Bertsioa).transform.SetParent(erroa.transform, false);
                PrefabUtility.SaveAsPrefabAsset(erroa, Aurrefab, out bool gordeta);
                if (!gordeta || bisuala == null)
                {
                    throw new InvalidOperationException($"Ezin izan da gorde {Aurrefab}");
                }

                var b = new Bounds(erroa.transform.position, Vector3.zero);
                foreach (MeshRenderer r in eredua.GetComponentsInChildren<MeshRenderer>(true))
                {
                    b.Encapsulate(r.bounds);
                }

                int tri = eredua.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3);
                egiaztapenak.Add($"Gordeta: {Aurrefab}; {tri} triangelu; kutxa {b.size.x:0.000} × {b.size.y:0.000} × {b.size.z:0.000} m (min {b.min.z:0.000}, max {b.max.z:0.000});"
                                 + $" muturra {mutur.x:0.000} {mutur.y:0.000} {mutur.z:0.000}; ezkerreko eskua {esku.x:0.000} {esku.y:0.000} {esku.z:0.000}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(aurrebista);
            }
        }
    }
}
