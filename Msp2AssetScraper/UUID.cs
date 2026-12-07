using System;
using System.Security.Cryptography;
using System.Text;

namespace Msp2AssetScraper
{
    public static class UUID
    {

        public static string GenerateKey(string name)
        {
            byte[] buf = Encoding.UTF8.GetBytes(name + "scraper1.0");
            byte[] guid = new byte[10];
            if (buf.Length < 10)
            {
                Array.Copy(buf, guid, buf.Length);
            }
            else
            {
                using (SHA1 sha1 = SHA1.Create())
                {
                    byte[] hash = sha1.ComputeHash(buf);
                    // Hash is 20 bytes, but we need 16. We loose some of "uniqueness", but I doubt it will be fatal
                    Array.Copy(hash, guid, 10);
                }
            }

            // Don't use Guid constructor, it tends to swap bytes. We want to preserve original string as hex dump.
            string guidS = string.Format("{0:x2}{1:x2}{2:x2}{3:x2}{4:x2}{5:x2}{6:x2}{7:x2}{8:x2}{9:x2}",
                guid[0], guid[1], guid[2], guid[3], guid[4], guid[5], guid[6], guid[7], guid[8], guid[9]);

            return guidS;
        }

    }
}
