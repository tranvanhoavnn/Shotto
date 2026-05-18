using System.Drawing;
using System.Windows.Forms;

namespace Shotto.Core
{
    public static class ClipboardHelper
    {
        public static bool CopyImage(Image image)
        {
            try
            {
                Clipboard.SetImage(image);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
