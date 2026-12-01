using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Eclipse.Efektuak
{
    /// <summary>
    /// A12.12: pertsonaien argiztapen lokalizatua (Ion: ilunpe giroa mantendu, baina aurpegiak, uniformeak eta etsai/aliatuak bereizi;
    /// argiztapen orokorra igo gabe). Misioetan neurtuta (A12.12, zenbakiekin): elkarrizketetan aurpegiak kasko-argiarekin bakarrik ikusten ziren
    /// (0,6–0,8, gainesposatuta; hura gabe 0,02–0,2) eta borrokan infektatuen gorputzak 0,03–0,04 ziren 3 m-ra.
    /// Teknika: pertsonaiek URP-ren rendering-layer propio bat dute (<see cref="Geruza"/>, "Light Layer 1"); argi hauek geruza horretako
    /// errendatzaileak bakarrik argitzen dituzte (hormak, zorua eta kit-a ez):
    /// - Kamerako betegarria (JokalariArgia.KameraBetegarria): pertsonaiak bakarrik, kameratik hurbil.
    /// - Pertsonaia-betegarriak (hurbilen dauden lauak): aurrealdea kameraren aldetik eta ertz-argia atzetik eta goitik (siluetak hondo
    ///   ilunetik bereizteko). A12.12 neurketa: argi norabidezko batekin egin zen lehenik, baina URP-k argi nagusi gisa hartzen zuen eta
    ///   ingurunea ere argitzen zuen (lurra 0 → 0,09, geruza-maskara gorabehera); argi puntualekin maskarak funtzionatzen du (lurra aldatu gabe).
    /// - Elkarrizketa-argia (NpcElkarrizketa): aurpegiaren 3/4-tik, elkarrizketak irauten duen bitartean; kasko-argia leunduta.
    /// Aliatuek, gainera, lanpara diegetiko bat dute (NpcLaguna): etsaiek ez (bereizgarria).
    /// Logika hutsa (EditMode probak) eta errendatzaileak markatzeko laguntzailea; ez du egoerarik gordetzen.
    /// </summary>
    public static class PertsonaiArgiak
    {
        /// <summary>Pertsonaien rendering-layer-a (bit 1, "Light Layer 1"). Ingurunea "Default" geruzan bakarrik dago (bit 0).</summary>
        public const uint Geruza = 1u << 1;

        /// <summary>Elkarrizketan kasko-argiaren biderkatzailea (1,7 m-ra aurpegia gainesposatzen zuen: p90 0,89).</summary>
        public const float ElkarrizketaKaskoa = 0.35f;

        /// <summary>Pertsonaia baten errendatzaile guztiak (malla, malla mugikorra) pertsonaien geruzara gehitu (Default mantenduta). Itzultzen du kopurua.</summary>
        public static int Markatu(GameObject pertsonaia)
        {
            if (pertsonaia == null)
            {
                return 0;
            }

            int n = 0;
            foreach (Renderer r in pertsonaia.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer || r is MeshRenderer)
                {
                    r.renderingLayerMask = MaskaraGehitu(r.renderingLayerMask);
                    n++;
                }
            }

            return n;
        }

        /// <summary>
        /// Argi bat pertsonaiak bakarrik argitzeko konfiguratu. URP-k runtime-n UniversalAdditionalLightData.renderingLayers irakurtzen du
        /// (A12.12 neurketa: Light.renderingLayerMask bakarrik ezarrita, maskara 0-rekin ere lurra argitzen zen); biak ezartzen dira.
        /// </summary>
        public static void PertsonaiakBakarrik(Light argia)
        {
            if (argia == null)
            {
                return;
            }

            argia.renderingLayerMask = (int)Geruza;
            argia.GetUniversalAdditionalLightData().renderingLayers = Geruza;
        }

        /// <summary>A14.4: HypJo bakarrik (rendering-layer bit 2, "Light Layer 2"): bizkar-argia (ez ingurunea, ez beste pertsonaiak).</summary>
        public const uint JokalariGeruza = 1u << 2;

        /// <summary>A14.4: jokalariaren errendatzaileei HypJo-ren geruza gehitu (pertsonaiena eta Default mantenduta). Itzultzen du kopurua.</summary>
        public static int MarkatuJokalaria(GameObject jokalaria)
        {
            if (jokalaria == null)
            {
                return 0;
            }

            int n = 0;
            foreach (Renderer r in jokalaria.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer || r is MeshRenderer)
                {
                    r.renderingLayerMask = r.renderingLayerMask | Geruza | JokalariGeruza;
                    n++;
                }
            }

            return n;
        }

        /// <summary>A14.4: argi bat HypJo bakarrik argitzeko (Light eta URP-ren datuak, biak).</summary>
        public static void JokalariaBakarrik(Light argia)
        {
            if (argia == null)
            {
                return;
            }

            argia.renderingLayerMask = (int)JokalariGeruza;
            argia.GetUniversalAdditionalLightData().renderingLayers = JokalariGeruza;
        }

        /// <summary>URP-k argiarentzat erabiltzen dituen rendering-layer-ak (probetarako eta diagnostikorako).</summary>
        public static uint UrpGeruzak(Light argia) => argia != null ? (uint)argia.GetUniversalAdditionalLightData().renderingLayers : 0u;

        /// <summary>Maskara bati pertsonaien geruza gehitu (lehendik zeuden bitak mantenduta).</summary>
        public static uint MaskaraGehitu(uint maskara) => maskara | Geruza;

        /// <summary>
        /// Ertz-argiaren kokapena: pertsonaiaren atzean (kameraren aurkako aldean, horizontalean) 0,8 m eta 0,65 m gora: sorbaldak, burua eta
        /// besoen ertzak argitzen ditu, aurrealdea ia ukitu gabe (silueta).
        /// </summary>
        public static Vector3 ErtzKokapena(Vector3 bularra, Vector3 kamera)
        {
            Vector3 h = bularra - kamera;
            h.y = 0f;
            h = h.sqrMagnitude > 1e-6f ? h.normalized : Vector3.forward;
            return bularra + h * 0.8f + Vector3.up * 0.65f;
        }

        /// <summary>Pertsonaia-betegarrien kopurua (hurbilen dauden pertsonaiak; Forward+: argi gehigarri arinak).</summary>
        public const int BetegarriKopurua = 4;

        /// <summary>Betegarria osorik distantzia honetaraino (m, jokalariarengandik); handik aurrera ahultzen da.</summary>
        public const float BetegarriOsoa = 8f;

        /// <summary>Distantzia honetatik aurrera betegarririk ez (urruneko etsaiak ilunpean: beldurra).</summary>
        public const float BetegarriMuga = 14f;

        /// <summary>Pertsonaia baten betegarriaren pisua (0..1) jokalariarekiko distantziaren arabera.</summary>
        public static float BetegarriPisua(float distantzia) =>
            distantzia <= BetegarriOsoa ? 1f : Mathf.Clamp01(1f - (distantzia - BetegarriOsoa) / (BetegarriMuga - BetegarriOsoa));

        /// <summary>Betegarriaren kokapena: pertsonaiaren bularretik kamerarantz 0,9 m eta 0,08 m gora (enborra, ez aurpegia bakarrik) (kamerari begira dagoen aldea argitzen du).</summary>
        public static Vector3 BetegarriKokapena(Vector3 bularra, Vector3 kamera)
        {
            Vector3 d = kamera - bularra;
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.back;
            return bularra + d * 0.9f + Vector3.up * 0.08f;
        }

        /// <summary>
        /// Elkarrizketa-argiaren kokapena: aurpegiaren aurrean, alde batera (~18°) eta gora. A12.12: 33°-rekin (0,55 m alboan) Rocketbox-en
        /// aurpegien erdiko jostura (normal-etena) marra gogor gisa agertzen zen erretratuan; angelu txikiagoarekin bolumena eta jostura ezkutuan.
        /// </summary>
        public static Vector3 GakoKokapena(Vector3 burua, Vector3 aurrea, Vector3 eskuina) => burua + aurrea * 0.9f + eskuina * 0.3f + Vector3.up * 0.3f;
    }
}
