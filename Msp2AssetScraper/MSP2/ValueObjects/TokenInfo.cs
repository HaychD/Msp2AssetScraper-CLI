using Newtonsoft.Json.Linq;
using System;

namespace Msp2AssetScraper.MSP2.ValueObjects
{
    [Serializable]
    public class TokenInfo
    {
        public static TokenInfo Parse(string json)
        {
            try
            {
                var jObj = JObject.Parse(json);

                if(jObj is null)
                    return null;

                TokenInfo tokenInfo = new TokenInfo
                {
                    AccessToken = jObj["access_token"].Value<string>(),
                    RefreshToken = jObj["refresh_token"].Value<string>(),
                    ExpiresIn = jObj["expires_in"].Value<long>(),
                    TokenType = jObj["token_type"].Value<string>()
                };

                tokenInfo.expiresAt = DateTime.UtcNow.AddSeconds((double)tokenInfo.ExpiresIn * 0.8);
                return tokenInfo;
            }
            catch(Exception) { return null; }
        }

        public bool IsExpired()
            => DateTime.UtcNow > expiresAt;

        public TokenInfo()
        {
        }

        public string AccessToken;

        public string RefreshToken;

        public long ExpiresIn;

        public string TokenType;

        private DateTime expiresAt;
    }
}
