using System.Collections;
using System.Linq;
using Eclipse.Borroka;
using Eclipse.Inbentarioak;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A9: fusilaren proba Play moduan (BatchBorrokaProba -eclipseFusila), 04_BorrokaProba-n (eszena propioa, PF_Etsaia_Proba primitiboak,
    /// HypJo CC BY, fusila CC BY): bilketa, inbentarioa (2. ranura), arma-aldaketa, IK-a (eskumuturrak helburuetan), tiro automatikoa,
    /// kaltea eta atribuzioa (KalteaJaso bide bera), birkarga automatikoa, bizkarrean eramatea eta HUD-a. Kapturak neutro_* (Claude-k ikus ditzake).
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private sealed class FusilProbaKontrola : BorrokaProbaKontrola
        {
            private Camera _gertukoa;

            /// <summary>Kamera jokalariaren inguruan: aurrera/alboa/gora (m, jokalariaren ardatzetan), begiratzeko altuera eta FOV-a.</summary>
            private IEnumerator Ikuspegia(string izena, float aurrera, float alboa, float gora, float begiraAltuera, float fov, Vector3? begiraLekua = null)
            {
                Transform j = _cc.transform;
                Vector3 helburua = begiraLekua ?? j.position + Vector3.up * begiraAltuera;
                _gertukoa.transform.position = j.position + j.forward * aurrera + j.right * alboa + Vector3.up * gora;
                _gertukoa.transform.LookAt(helburua);
                _gertukoa.fieldOfView = fov;
                yield return Argazkia(izena, _gertukoa);
            }

            /// <summary>Borroka-HUD-a bakarrik (31. geruza, fondo neutro iluna, 1920×1080): bizitza, munizioa, armen zerrenda eta mezuak.</summary>
            private IEnumerator HudArgazkia(string izena)
            {
                yield return null;
                Canvas oihala = _hud.Oihala;
                var kamera = new GameObject("HudUI_Kamera").AddComponent<Camera>();
                kamera.enabled = false;
                kamera.cullingMask = 1 << 31;
                kamera.clearFlags = CameraClearFlags.SolidColor;
                kamera.backgroundColor = new Color(0.06f, 0.07f, 0.08f);
                var geruzak = oihala.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => t.gameObject.layer);
                foreach (Transform t in geruzak.Keys)
                {
                    t.gameObject.layer = 31;
                }

                RenderMode aurrekoa = oihala.renderMode;
                oihala.renderMode = RenderMode.ScreenSpaceCamera;
                oihala.worldCamera = kamera;
                oihala.planeDistance = 1f;
                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                kamera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                kamera.Render();
                RenderTexture.active = rt;
                var irudia = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                irudia.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                irudia.Apply();
                RenderTexture.active = null;
                kamera.targetTexture = null;
                oihala.worldCamera = null;
                oihala.renderMode = aurrekoa;
                foreach (var g in geruzak)
                {
                    if (g.Key != null)
                    {
                        g.Key.gameObject.layer = g.Value;
                    }
                }

                QaKapturak.Gorde(irudia.EncodeToPNG(), _kapturak, $"neutro_UI_{izena}.png");
                Destroy(irudia);
                rt.Release();
                Destroy(rt);
                Destroy(kamera.gameObject);
            }

            private void IkNeurtu(string izena, float muga)
            {
                Transform eskuina = _an.GetBoneTransform(HumanBodyBones.RightHand);
                Transform ezkerra = _an.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform f = _arma.Fusila.transform;
                Vector3 eskuinHelburua = f.TransformPoint(JokalariFusilIK.EskuinEskumuturra);
                Vector3 ezkerHelburua = f.TransformPoint(_arma.FusilEskuEzkerra + JokalariFusilIK.EzkerEskumuturra);
                float de = Vector3.Distance(eskuina.position, eskuinHelburua);
                float dz = Vector3.Distance(ezkerra.position, ezkerHelburua);
                Oharra($"{izena}: eskumuturrak fusilaren gainean (IK ≤ {muga * 100f:0} cm)", de <= muga && dz <= muga, $"eskuina {de * 100f:0.0} cm, ezkerra {dz * 100f:0.0} cm");
                Transform besoE = _an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                Transform besaurreE = _an.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                Transform besoS = _an.GetBoneTransform(HumanBodyBones.RightUpperArm);
                float luzera = Vector3.Distance(besoE.position, besaurreE.position) + Vector3.Distance(besaurreE.position, ezkerra.position);
                Datua($"{izena}:", $"ezkerreko besoa {luzera:0.000} m; sorbaldatik helburura: ezkerra {Vector3.Distance(besoE.position, ezkerHelburua):0.000} m, "
                                   + $"eskuina {Vector3.Distance(besoS.position, eskuinHelburua):0.000} m");
            }

            protected override IEnumerator Exekutatu()
            {
                yield return Prestatu();
                _kapturak = QaKapturak.Azpikarpeta("A9_Fusila");
                _gertukoa = new GameObject("FusilProba_Kamera").AddComponent<Camera>();
                _gertukoa.enabled = false;
                _gertukoa.nearClipPlane = 0.02f;
                ModuaM.Invoke(_kontrola, new object[] { true });
                Inbentarioa inb = GameManager.Saioa.Inbentarioa;

                // ---------- Hasierako egoera: EMP 1. ranuran, fusilik ez ----------
                yield return Kokatu(new Vector3(0f, 0f, -6f), 0f);
                Oharra("Hasieran EMP eskuan eta inbentarioko 1. ranuran", _arma.Aktiboa == ArmaMota.Emp && !_arma.FusilaDu && inb.Bizkorrak[0].Elementua?.Id == ElementuDatuak.EmpPistolaId
                    && inb.Bizkorrak[1].Hutsik && inb.Hautatua == 0, $"{_arma.Aktiboa}, 1: {inb.Bizkorrak[0].Elementua?.Id}, 2: {(inb.Bizkorrak[1].Hutsik ? "hutsik" : inb.Bizkorrak[1].Elementua.Id)}");
                Oharra("Fusilik gabe ezin da aldatu (2)", !_arma.ArmaAldatu(ArmaMota.Fusila) && _arma.Aktiboa == ArmaMota.Emp);
                Oharra("HUD: EMP etiketa, zerrendarik ez", _hud.ArmaTestua.Contains("E M P") && _hud.ArmaZerrendaTestua.Length == 0, _hud.ArmaTestua);

                // ---------- Bilketa ----------
                FusilBilketa bilketa = FusilBilketa.Sortu(_cc.transform.position + _cc.transform.forward * 2.2f);
                yield return Itxaron(0.6f);
                yield return Ikuspegia("F01_bilketa", 1.1f, 2.6f, 1.5f, 0.8f, 40f, bilketa.transform.position + Vector3.up * 0.9f);
                yield return Kokatu(bilketa.transform.position, 0f);
                yield return Itxaron(0.5f);
                Oharra("Bilketa: fusila lortuta, eskuan eta 2. ranuran", _arma.FusilaDu && _arma.Aktiboa == ArmaMota.Fusila && inb.Bizkorrak[1].Elementua?.Id == ElementuDatuak.FusilaId
                    && inb.Hautatua == 1 && bilketa == null, $"{_arma.Aktiboa}, 2: {inb.Bizkorrak[1].Elementua?.Id}, bilketa {(bilketa == null ? "kenduta" : "oraindik")}");
                string hasierakoMunizioa = $"{GameSession.FusilKargadoreHasiera} / {GameSession.FusilErreserbaHasiera}";
                Oharra($"Fusila: {hasierakoMunizioa} eta HUD-a (etiketa eta zerrenda)", _arma.FusilLogika.Kargadorean == GameSession.FusilKargadoreHasiera && _arma.FusilLogika.Erreserba == GameSession.FusilErreserbaHasiera && _hud.ArmaTestua.Contains("F U S I L A")
                    && _hud.ArmaZerrendaTestua.Contains("[2] FUSILA") && _hud.MunizioTestua == hasierakoMunizioa, $"{_hud.MunizioTestua} · {_hud.ArmaTestua}");
                string[] okerrak = _arma.Fusila.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials.Select(m => m == null ? $"{r.name}: null" : !m.shader.isSupported ? m.shader.name : null)).Where(s => s != null).ToArray();
                Oharra("Fusilaren materialak (null-ik eta magentarik ez)", okerrak.Length == 0, string.Join(", ", okerrak));
                Oharra("Pistola ezkutatuta fusila eskuan dagoela", !_arma.Pistola.gameObject.activeSelf);
                yield return HudArgazkia("H1_fusila_lortuta");

                // ---------- Prest-jarrera eta IK ----------
                yield return Kokatu(new Vector3(0f, 0f, -6f), 0f);
                yield return Itxaron(0.8f);
                IkNeurtu("Prest-jarrera", 0.035f);
                yield return Ikuspegia("F02_prest_alboa", 0.35f, 1.35f, 1.35f, 1.15f, 40f);
                yield return Ikuspegia("F03_prest_hiru_laurden", 2.4f, 1.5f, 1.55f, 1.05f, 40f);

                // ---------- Apuntatu ----------
                // Etsairik gabeko puntu batera (eskuineko horma): tiro automatikoak ez du kalte-probaren etsaia jotzen.
                Vector3 jomuga = _cc.transform.position + _cc.transform.forward * 10f + _cc.transform.right * 3.5f + Vector3.up * 1.3f;
                _arma.Apuntatu(true);
                yield return Begiratu(jomuga);
                yield return Itxaron(0.6f);
                yield return Begiratu(jomuga);
                IkNeurtu("Apuntatzen", 0.035f);
                Vector3 kanoia = _arma.Fusila.transform.forward;
                Vector3 nora = (_arma.ApuntuPuntua() - _arma.Fusila.Mutura.position).normalized;
                float angelua = Vector3.Angle(kanoia, nora);
                Oharra("Apuntatzean kanoia erretikulara (≤ 4°)", angelua <= 4f, $"{angelua:0.0}°");
                yield return Argazkia("F04_apuntatu_3p", _kamera);
                yield return Ikuspegia("F05_apuntatu_alboa", 0.45f, 1.4f, 1.5f, 1.35f, 38f);
                yield return Ikuspegia("F06_apuntatu_aurrea", 2.2f, 0.6f, 1.5f, 1.35f, 40f);

                // ---------- Tiro automatikoa: 1 s eutsita ----------
                int tiroak = 0;
                int hasierakoa = _arma.FusilLogika.Kargadorean;
                bool argazkia = false;
                float amaiera = Time.time + 1f;
                while (Time.time < amaiera)
                {
                    if (_arma.TiroEgin(tiroak == 0) == TiroEmaitza.Tiro)
                    {
                        tiroak++;
                        if (tiroak == 4 && !argazkia)
                        {
                            argazkia = true;
                            Transform j = _cc.transform;
                            _gertukoa.transform.position = j.position + j.forward * 0.55f + j.right * 1.4f + Vector3.up * 1.5f;
                            _gertukoa.transform.LookAt(j.position + j.forward * 0.6f + Vector3.up * 1.35f);
                            _gertukoa.fieldOfView = 40f;
                            yield return Argazkia("F07_tiroa_alboa", _gertukoa);
                            yield return Argazkia("F08_tiroa_3p", _kamera);
                            continue;
                        }
                    }

                    MuguFotograma();
                    yield return null;
                }

                Oharra("Tiro automatikoa (1 s eutsita: 7–11 tiro, kargadorea jaitsi)", tiroak >= 7 && tiroak <= 11 && _arma.FusilLogika.Kargadorean == hasierakoa - tiroak,
                    $"{tiroak} tiro, {hasierakoa} → {_arma.FusilLogika.Kargadorean}");

                // ---------- Kaltea eta atribuzioa (KalteaJaso bide bera) ----------
                yield return Kokatu(_irekia.transform.position - _irekia.transform.forward * 5f, _irekia.transform.eulerAngles.y);
                _irekia.Bizitza.UnekoaEzarri(_irekia.Bizitza.Gehienez);
                float hp0 = _irekia.Bizitza.Unekoa;
                yield return Itxaron(0.2f);
                yield return Tiro("Fusila → etsaia", _irekia, KalteZona.Enborra, 0.45f);
                Oharra("Fusilaren kaltea: 13 enborrean", Mathf.Approximately(hp0 - _irekia.Bizitza.Unekoa, JokalariArma.FusilKaltea), $"{hp0:0} → {_irekia.Bizitza.Unekoa:0}");

                // ---------- Birkarga automatikoa (kargadorea hutsik) ----------
                yield return Kokatu(new Vector3(0f, 0f, -6f), 0f);
                _arma.FusilLogika.EgoeraEzarri(0, 45);
                yield return Itxaron(0.2f);
                TiroEmaitza hutsa = _arma.TiroEgin(true);
                Oharra("Hutsik: birkarga automatikoa hasi da", hutsa == TiroEmaitza.Hutsik && _arma.FusilLogika.Birkargatzen, $"{hutsa}, birkargatzen {_arma.FusilLogika.Birkargatzen}");
                yield return Itxaron(1.05f);
                yield return Ikuspegia("F09_birkarga_alboa", 0.45f, 1.35f, 1.45f, 1.2f, 40f);
                yield return HudArgazkia("H2_fusila_birkargatzen");
                yield return Itxaron(1.4f);
                Oharra("Birkarga amaituta: 30 / 15", _arma.FusilLogika.Kargadorean == 30 && _arma.FusilLogika.Erreserba == 15 && !_arma.FusilLogika.Birkargatzen,
                    $"{_arma.FusilLogika.Kargadorean} / {_arma.FusilLogika.Erreserba}");
                _arma.Apuntatu(false);

                // ---------- EMP-ra itzuli: fusila bizkarrean ----------
                yield return Itxaron(0.5f);
                bool aldatuta = _arma.ArmaAldatu(ArmaMota.Emp);
                TiroEmaitza aldatzean = _arma.TiroEgin();
                Oharra("Aldatzen ari dela ez du tirorik egiten", aldatzean == TiroEmaitza.Itxaron && _arma.Aldatzen, aldatzean.ToString());
                yield return Itxaron(0.8f);
                Oharra("1: EMP-ra aldatu", aldatuta && _arma.Aktiboa == ArmaMota.Emp && inb.Hautatua == 0 && _hud.ArmaTestua.Contains("E M P"));
                float bizkarra = Vector3.Distance(_arma.Fusila.transform.position, _an.GetBoneTransform(HumanBodyBones.RightHand).position);
                Transform bularra = _an.GetBoneTransform(HumanBodyBones.UpperChest) ?? _an.GetBoneTransform(HumanBodyBones.Chest);
                Vector3 lokala = _cc.transform.InverseTransformPoint(_arma.Fusila.transform.position + _arma.Fusila.transform.forward * 0.19f);
                Oharra("Fusila bizkarrean (eskutik urrun, bularraren atzean)", bizkarra > 0.25f && lokala.z < -0.1f && _arma.Pistola.gameObject.activeSelf,
                    $"eskutik {bizkarra:0.00} m, erdia {lokala.x:0.00} {lokala.y:0.00} {lokala.z:0.00}");
                yield return Ikuspegia("F10_bizkarra_emp", -2.2f, 1.1f, 1.7f, 1.25f, 40f);
                yield return Ikuspegia("F11_emp_hiru_laurden", 2.4f, 1.5f, 1.55f, 1.05f, 40f);
                yield return HudArgazkia("H3_emp_normala");

                // ---------- EMP: apuntatu, tiroa, birkarga eta energiarik gabe (larrialdiko karga) ----------
                _arma.Apuntatu(true);
                yield return Begiratu(jomuga);
                yield return Itxaron(0.6f);
                yield return Begiratu(jomuga);
                Oharra("EMP eskuan apuntatzean (pistola ikusgai, fusila bizkarrean)", _arma.Pistola.gameObject.activeSelf && _arma.Aktiboa == ArmaMota.Emp
                    && Vector3.Distance(_arma.Pistola.transform.position, _an.GetBoneTransform(HumanBodyBones.RightHand).position) < 0.15f);
                yield return Ikuspegia("F12_emp_apuntatu_alboa", 0.45f, 1.4f, 1.5f, 1.35f, 38f);
                yield return Argazkia("F13_emp_apuntatu_3p", _kamera);
                TiroEmaitza empTiroa = _arma.TiroEgin();
                Oharra("EMP tiroa", empTiroa == TiroEmaitza.Tiro, empTiroa.ToString());
                yield return Ikuspegia("F14_emp_tiroa_alboa", 0.45f, 1.4f, 1.5f, 1.35f, 38f);
                _arma.Logika.EgoeraEzarri(2, 20);
                yield return Itxaron(0.35f);
                Oharra("EMP birkarga (R)", _arma.Birkargatu() && _arma.Logika.Birkargatzen);
                yield return Itxaron(0.7f);
                yield return Ikuspegia("F15_emp_birkarga_alboa", 0.45f, 1.4f, 1.5f, 1.3f, 38f);
                yield return Itxaron(1f);
                Oharra("EMP birkarga amaituta: 8 / 14", _arma.Logika.Kargadorean == 8 && _arma.Logika.Erreserba == 14, $"{_arma.Logika.Kargadorean} / {_arma.Logika.Erreserba}");
                _arma.Logika.EgoeraEzarri(0, 0);
                yield return Itxaron(0.4f);
                Oharra("EMP 0 / 0: larrialdiko karga eta HUD-a", _arma.Logika.LarrialdiKarga && _hud.MunizioTestua == "0 / 0", _hud.MunizioTestua);
                yield return Argazkia("F16_emp_larrialdia_3p", _kamera);
                yield return HudArgazkia("H4_emp_larrialdia");
                _arma.Logika.EgoeraEzarri(8, 24);
                _arma.Apuntatu(false);
                yield return Itxaron(0.4f);
                Oharra("Q: txandakatu (EMP → fusila → EMP)", _arma.ArmaAldatu(ArmaMota.Fusila) && _arma.Aktiboa == ArmaMota.Fusila);
                yield return Itxaron(0.5f);
                Oharra("Fusil-balen kaxa: +15 erreserbara", MunizioZelulaProba());
                yield return ZientzialariaErretratuak();
                yield return DistiraProba();
                Amaituta = true;
            }

            /// <summary>A9: zientzialaria (UAL CC0 + pieza propioak, bi tonu eta datu-tableta) hiru jarreratan: geldi, oinez eta lanean.</summary>
            private IEnumerator ZientzialariaErretratuak()
            {
                GameObject aurrefab = Resources.Load<GameObject>("Npc/PF_Npc_Zientzialaria");
                if (aurrefab == null)
                {
                    Oharra("A9: zientzialariaren aurrefabrikatua (Resources/Npc)", false);
                    yield break;
                }

                foreach (Etsaia e in FindObjectsByType<Etsaia>(FindObjectsInactive.Exclude))
                {
                    e.gameObject.SetActive(false);
                }

                yield return Kokatu(new Vector3(0f, 0f, -14f), 0f);
                Vector3 lekua = new Vector3(0f, 0f, -9f);
                GameObject z = Instantiate(aurrefab, lekua, Quaternion.Euler(0f, 180f, 0f));
                foreach (MonoBehaviour b in z.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    b.enabled = false;
                }

                if (z.TryGetComponent(out UnityEngine.AI.NavMeshAgent agentea))
                {
                    agentea.enabled = false;
                }

                Animator an = z.GetComponentInChildren<Animator>();
                an.enabled = true;
                SkinnedMeshRenderer gorputza = z.GetComponentInChildren<SkinnedMeshRenderer>();
                string[] mat = gorputza.sharedMaterials.Select(m => m != null ? m.name : "null").ToArray();
                Oharra("A9: zientzialaria bi tonutan (gorputza + artikulazioak) eta datu-tableta",
                    mat.Length == 2 && mat[0] == "M_Npc_Zientzialaria" && mat[1] == "M_Npc_Zientzialaria_Juntak" && z.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Tableta"),
                    string.Join(", ", mat));
                Camera k = _gertukoa;
                void Begira(Vector3 kamera, float altuera, float fov)
                {
                    k.transform.position = lekua + kamera;
                    k.transform.LookAt(lekua + Vector3.up * altuera);
                    k.fieldOfView = fov;
                }

                yield return Itxaron(0.8f);
                Begira(new Vector3(0.9f, 1.35f, -3.0f), 1.0f, 38f);
                yield return Argazkia("Z01_zientzialaria_geldi", k);
                Begira(new Vector3(-0.35f, 1.55f, -1.2f), 1.35f, 34f);
                yield return Argazkia("Z02_zientzialaria_gertutik", k);
                an.SetFloat("Abiadura", 1f);
                yield return Itxaron(0.9f);
                Begira(new Vector3(2.6f, 1.3f, -1.6f), 1.0f, 38f);
                yield return Argazkia("Z03_zientzialaria_oinez", k);
                an.SetFloat("Abiadura", 0f);
                an.SetBool("Lanean", true);
                yield return Itxaron(1.2f);
                Begira(new Vector3(1.4f, 1.4f, -2.4f), 1.0f, 38f);
                yield return Argazkia("Z04_zientzialaria_lanean", k);
                Destroy(z);
                yield return null;
            }

            /// <summary>A9: AUKERAK → DISTIRA: esposizio-bolumena eta argitasun neurtua (eszena neutroa); aurreko balioa berrezartzen da.</summary>
            private IEnumerator DistiraProba()
            {
                float aurrekoa = Jokoa.JokoAukerak.Distira;
                Efektuak.PostProzesua.Aplikatu(_kamera);
                yield return Kokatu(new Vector3(0f, 0f, -6f), 0f);
                Jokoa.JokoAukerak.Distira = 0f;
                float e0 = Efektuak.PostProzesua.DistiraEguneratu();
                yield return Itxaron(0.3f);
                float l0 = Argitasuna(_kamera);
                yield return Argazkia("F17_distira_0", _kamera);
                Jokoa.JokoAukerak.Distira = 0.9f;
                float e1 = Efektuak.PostProzesua.DistiraEguneratu();
                yield return Itxaron(0.3f);
                float l1 = Argitasuna(_kamera);
                yield return Argazkia("F18_distira_plus09", _kamera);
                Oharra("A9: DISTIRA +0,9: esposizioa igo eta irudia argiago (ingurune neutroa)", e1 > e0 + 0.85f && l1 > l0 * 1.15f,
                    $"esposizioa {e0:0.00} → {e1:0.00}, argitasuna {l0:0.000} → {l1:0.000}");
                Jokoa.JokoAukerak.Distira = aurrekoa;
                Efektuak.PostProzesua.DistiraEguneratu();
                Oharra("A9: DISTIRA aurreko balioa berrezarrita", Mathf.Approximately(Jokoa.JokoAukerak.Distira, aurrekoa), $"{aurrekoa:0.00}");
            }

            /// <summary>Kameraren irudiaren batez besteko argitasuna (320×180).</summary>
            private static float Argitasuna(Camera kamera)
            {
                var rt = new RenderTexture(320, 180, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                kamera.targetTexture = rt;
                kamera.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(320, 180, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
                t.Apply();
                RenderTexture.active = null;
                kamera.targetTexture = null;
                float batura = t.GetPixels().Sum(c => c.grayscale);
                float emaitza = batura / (320 * 180);
                Destroy(t);
                rt.Release();
                Destroy(rt);
                return emaitza;
            }

            private bool MunizioZelulaProba()
            {
                int aurretik = _arma.FusilLogika.Erreserba;
                MunizioZelula kaxa = MunizioZelula.Sortu(_cc.transform.position, null, null, MunstroHarrapakina.FusilBalak, ArmaMota.Fusila);
                kaxa.SendMessage("Hartu", _cc.GetComponent<Collider>(), SendMessageOptions.DontRequireReceiver);
                return _arma.FusilLogika.Erreserba == aurretik + MunstroHarrapakina.FusilBalak;
            }
        }
    }
}
