using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A7: Asset Store paketeen integrazio itsua (Ion-en B erabakia, 2026-11-20): METADATU TEKNIKOAK bakarrik (irakurketa hutsa, ez du
    /// ezer aldatzen): FBX-en inportazio-mota, klipak, hezurrak, triangeluak, materialen shader-ak eta testura-propietateak, aurrefabrikatuen
    /// osagaiak. Ez du irudirik sortzen. Erabilera: -eclipseKarpeta "Assets/ThirdParty/&lt;paketea&gt;". Marka: ECL_ASMETADATUAK_OK/ERROR.
    /// </summary>
    public static class AssetStoreMetadatuak
    {
        private const string Marka = "ECL_ASMETADATUAK";

        public static void BatchAztertu()
        {
            int kodea = 1;
            var lerroak = new List<string>();
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-eclipseKarpeta");
            string karpeta = i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            var informea = new Informea("AssetStoreMetadatuak", Marka, "Aurrebista (irakurketa hutsa)", karpeta ?? "-", "Asset Store metadatuak (B)");
            try
            {
                if (string.IsNullOrEmpty(karpeta) || !AssetDatabase.IsValidFolder(karpeta))
                {
                    throw new ArgumentException($"Karpeta ez da baliozkoa: {karpeta}");
                }

                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { karpeta }))
                {
                    string bidea = AssetDatabase.GUIDToAssetPath(guid);
                    var inp = AssetImporter.GetAtPath(bidea) as ModelImporter;
                    lerroak.Add($"## {bidea}");
                    if (inp == null)
                    {
                        continue;
                    }

                    lerroak.Add($"- animationType {inp.animationType}, avatarSetup {inp.avatarSetup}, globalScale {inp.globalScale}, useFileScale {inp.useFileScale}, importAnimation {inp.importAnimation}");
                    foreach (ModelImporterClipAnimation c in inp.clipAnimations.Length > 0 ? inp.clipAnimations : inp.defaultClipAnimations)
                    {
                        lerroak.Add($"- klipa '{c.name}' {c.firstFrame:0}-{c.lastFrame:0} loop {c.loopTime}");
                    }

                    UnityEngine.Object[] guztiak = AssetDatabase.LoadAllAssetsAtPath(bidea);
                    foreach (AnimationClip k in guztiak.OfType<AnimationClip>().Where(k => !k.name.StartsWith("__preview", StringComparison.Ordinal)))
                    {
                        lerroak.Add($"- AnimationClip '{k.name}' {k.length:0.00} s, humanoid {k.humanMotion}, loop {k.isLooping}");
                    }

                    Avatar avatar = guztiak.OfType<Avatar>().FirstOrDefault();
                    lerroak.Add($"- Avatar: {(avatar != null ? $"{avatar.name} valid {avatar.isValid} human {avatar.isHuman}" : "ez")}");
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(bidea);
                    if (go != null)
                    {
                        Transform[] hezurrak = go.GetComponentsInChildren<Transform>(true);
                        lerroak.Add($"- {hezurrak.Length} transform: {string.Join(", ", hezurrak.Select(t => t.name).Take(80))}");
                        foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            lerroak.Add($"- SMR '{r.name}': {r.sharedMesh?.triangles.Length / 3} triangelu, {r.bones.Length} hezur, kutxa {r.sharedMesh?.bounds.size}, materialak [{string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "null"))}]");
                        }

                        Renderer[] rr = go.GetComponentsInChildren<Renderer>(true);
                        Bounds b = rr.Length > 0 ? rr[0].bounds : new Bounds();
                        foreach (Renderer r in rr)
                        {
                            b.Encapsulate(r.bounds);
                        }

                        lerroak.Add($"- muga-kutxa: {b.size} (erdia {b.center})");
                    }
                }

                foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { karpeta }))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    IEnumerable<string> testurak = m.GetTexturePropertyNames().Where(n => m.GetTexture(n) != null).Select(n => $"{n}={m.GetTexture(n).name}");
                    lerroak.Add($"- Materiala {AssetDatabase.GUIDToAssetPath(guid)}: shader '{m.shader.name}' (onartua {m.shader.isSupported}); {string.Join(", ", testurak)}");
                }

                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { karpeta }))
                {
                    string bidea = AssetDatabase.GUIDToAssetPath(guid);
                    var p = AssetDatabase.LoadAssetAtPath<GameObject>(bidea);
                    IEnumerable<string> osagaiak = p.GetComponentsInChildren<Component>(true).Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name).Distinct();
                    Animator an = p.GetComponentInChildren<Animator>(true);
                    lerroak.Add($"- Aurrefab {bidea}: {string.Join(", ", osagaiak)}; animator {(an != null ? $"{an.runtimeAnimatorController?.name} avatar {an.avatar?.name}" : "-")}");
                }

                foreach (string guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { karpeta }))
                {
                    var ac = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
                    lerroak.Add($"- AnimatorController {ac.name}: parametroak [{string.Join(", ", ac.parameters.Select(x => $"{x.name}:{x.type}"))}], egoerak [{string.Join(", ", ac.layers.SelectMany(l => l.stateMachine.states).Select(s => $"{s.state.name}={s.state.motion?.name}"))}]");
                }

                informea.Atala("Metadatuak", lerroak);
                informea.AmaituOndo($"{lerroak.Count} lerro");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                informea.Atala("Metadatuak (errorearen aurretik)", lerroak);
                informea.AmaituErrorearekin(salbuespena.ToString());
            }

            EditorApplication.Exit(kodea);
        }
    }
}
