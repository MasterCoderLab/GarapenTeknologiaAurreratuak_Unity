using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.Misioak
{
    /// <summary>
    /// A14.3: eszena bat kargatzean, Resources/Talkak/TK_&lt;eszena&gt; badago, talka osagarriak "Talka_Osagarriak" erroan sortzen ditu
    /// (kolisio estatikoak, errendatzailerik gabe). Behin bakarrik eszena bakoitzeko; datuak eszenaz kanpo daude (eszenak ez dira ukitzen).
    /// Build-etan ere aktibo. Ez du egoerarik gordetzen eremu estatikoetan.
    /// </summary>
    public static class TalkaOsagarriKargatzailea
    {
        public const string ErroIzena = "Talka_Osagarriak";
        private const string Marka = "ECL_TALKAK";
        private const int IgnoreRaycast = 2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Erregistratu()
        {
            SceneManager.sceneLoaded -= Kargatuta;
            SceneManager.sceneLoaded += Kargatuta;
            Jarri(SceneManager.GetActiveScene());
        }

        private static void Kargatuta(Scene eszena, LoadSceneMode modua) => Jarri(eszena);

        /// <summary>Eszena batean talka osagarriak jarri (badaude, ez da berriz sortzen). Datu gabeko eszenetan: null.</summary>
        public static GameObject Jarri(Scene eszena)
        {
            if (!eszena.IsValid() || !eszena.isLoaded)
            {
                return null;
            }

            foreach (GameObject o in eszena.GetRootGameObjects())
            {
                if (o.name == ErroIzena)
                {
                    return o;
                }
            }

            var datuak = Resources.Load<TalkaOsagarriak>(TalkaOsagarriak.Bidea(eszena.name));
            if (datuak == null)
            {
                return null;
            }

            var erroa = new GameObject(ErroIzena);
            SceneManager.MoveGameObjectToScene(erroa, eszena);
            int kaxak = 0, kapsulak = 0, okerrak = 0;
            foreach (TalkaOsagarriak.Elementua e in datuak.Elementuak)
            {
                if (e.Tamaina.x <= 0f || e.Tamaina.y <= 0f || (e.Mota == TalkaOsagarriak.TalkaMota.Kaxa && e.Tamaina.z <= 0f))
                {
                    okerrak++;
                    continue;
                }

                var o = new GameObject(e.Iturria);
                o.transform.SetParent(erroa.transform, false);
                o.transform.SetPositionAndRotation(e.Kokapena, e.Biraketa);
                if (e.KameraEz)
                {
                    o.layer = IgnoreRaycast;
                }

                if (e.Mota == TalkaOsagarriak.TalkaMota.Kaxa)
                {
                    o.AddComponent<BoxCollider>().size = e.Tamaina;
                    kaxak++;
                }
                else
                {
                    var k = o.AddComponent<CapsuleCollider>();
                    k.radius = e.Tamaina.x;
                    k.height = e.Tamaina.y;
                    k.direction = Mathf.Clamp(e.Norabidea, 0, 2);
                    kapsulak++;
                }
            }

            Debug.Log($"{Marka}_OK {eszena.name}: {kaxak} kaxa, {kapsulak} kapsula{(okerrak > 0 ? $", {okerrak} baztertuta (tamaina okerra)" : string.Empty)}");
            return erroa;
        }
    }
}
