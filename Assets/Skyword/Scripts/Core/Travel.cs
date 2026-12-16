using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using Skyword.Screens;
using Skyword.UI;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        bool travelling;
        public bool InTransit => travelling;
        public void NextLevel(int from)
        {
            if (travelling || !Save.IsUnlocked(from + 1))
                return;
            mapPage = from / 10;
            var map = CreateScreen("Map");
            MapScreen.Build(this, map, from % 50 == 0 ? from + 1 : from);
            map.GetComponent<MapScreen>().Choose(from + 1);
        }
        void Travel(string destination, System.Action swap)
        {
            if (activeScreen == null)
            {
                swap();
                return;
            }
            if (!travelling)
                StartCoroutine(FadeScreen(swap));
        }
        IEnumerator FadeScreen(System.Action swap)
        {
            travelling = true;
            var sheet = UiKit.Full(Root, "Fade").gameObject.AddComponent<Image>();
            try
            {
                var dusk = UiKit.Hex("#16243D");
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .13f)
                {
                    dusk.a = t;
                    sheet.color = dusk;
                    yield return null;
                }
                dusk.a = 1;
                sheet.color = dusk;
                swap();
                sheet.transform.SetAsLastSibling();
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .19f)
                {
                    dusk.a = 1 - t;
                    sheet.color = dusk;
                    yield return null;
                }
            }
            finally { Destroy(sheet.gameObject); travelling = false; }
        }
    }
}
