using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using System.Linq;
using Msp2AssetScraper.MSP2.ValueObjects;
using Msp2AssetScraper.Extensions;
using System.Drawing;

namespace Msp2AssetScraper.MSP2
{
    public static class Server
    {

        private enum ContentTypes
        {
            None,
            AppBson,
            AppJson,
            AppJsonList,
            AppFormUrlEncoded
        }

        private static Dictionary<string, string> EndpointServices = new Dictionary<string, string>();
        private static readonly List<string> NonEuServers = new List<string>()
        {
            "US",
            "CA",
            "AU",
            "NZ"
        };

        private static string PlayerName = "";
        private static string PlayerGender = "";
        private static string CountryServer = "";
        private static string GameId = "";
        private static TokenInfo PlayerTokenData = new TokenInfo();

        private static string LoginId = "";
        private static string ProfileId = "";
        private static string AvatarId = "";
        private static string AvatarFaceId = "";
        private static string AvatarFullId = "";
        private static string AvatarRawId = "";

        #region GetPrivateDataFunctions
        public static string GetPlayerName()
            => PlayerName;

        public static string GetPlayerGender()
            => PlayerGender;

        public static string GetCountryServer()
            => CountryServer;

        public static TokenInfo GetPlayerTokenData()
            => PlayerTokenData;

        public static string GetLoginId()
            => LoginId;

        public static string GetProfileId()
            => ProfileId;

        public static string GetAvatarId()
            => AvatarId;

        public static string GetAvatarFaceUrl()
            => $"{GetUgcCdn()}/{AvatarFaceId}";

        public static string GetAvatarFullUrl()
            => $"{GetUgcCdn()}/{AvatarFullId}";

        public static string GetAvatarRawUrl()
            => $"{GetUgcCdn()}/{AvatarRawId}";
        #endregion

        #region InitializerFunctions
        private static WebClient InitClientRequest(ContentTypes contentType = ContentTypes.None, bool needsAuth = false)
        {
            using(var wc = new WebClient())
            {
                wc.Headers[HttpRequestHeader.UserAgent] = @"Mozilla/5.0 (Windows NT 6.3; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/109.0.0.0 Safari/537.36 OPR/95.0.0.0";
                wc.Headers[HttpRequestHeader.Referer] = "https://moviestarplanet2.com/";
                wc.Headers.Add("Origin", "https://moviestarplanet2.com/");

                if(needsAuth && !(PlayerTokenData is null))
                    wc.Headers[HttpRequestHeader.Authorization] = $"{PlayerTokenData.TokenType} {PlayerTokenData.AccessToken}";

                switch(contentType)
                {
                    case ContentTypes.AppFormUrlEncoded:
                        wc.Headers[HttpRequestHeader.ContentType] = "application/x-www-form-urlencoded";
                        break;
                    case ContentTypes.AppBson:
                        wc.Headers[HttpRequestHeader.ContentType] = "application/bson";
                        wc.Headers[HttpRequestHeader.AcceptEncoding] = "gzip, deflate, br, zstd";
                        break;
                    case ContentTypes.AppJson:
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                        break;
                    case ContentTypes.AppJsonList:
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json-list";
                        break;
                }

                return wc;
            }
        }

        public static bool EndpointsAvailable()
            => EndpointServices.Count > 0;

        public static async Task InitEndpoints(string server)
            => await Task.Run(async () =>
            {
                if(EndpointServices.Count == 0)
                    using(var wc = InitClientRequest())
                    {
                        wc.Headers[HttpRequestHeader.Host] = "disco.mspapis.com";
                        var discoRes = await wc.DownloadStringTaskAsync($"https://disco.mspapis.com/disco/v1/services/msp2/{(NonEuServers.Contains(server) ? "us" : "eu")}");

                        if(!(discoRes is null))
                        {
                            CountryServer = server;
                            var servicesArr = JObject.Parse(discoRes)["Services"].Value<JArray>();

                            foreach(var service in servicesArr)
                                EndpointServices[service["Id"].Value<string>()] = service["Endpoint"].Value<string>();

                            await GetGameIdAsync();
                        }
                    }
            });

        private static async Task GetGameIdAsync()
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest())
                    {
                        var gameDataRes = await wc.DownloadStringTaskAsync($"{GetGameMetaData()}/v1/games");

                        if(!(gameDataRes is null))
                            GameId = JArray.Parse(gameDataRes).Cast<JObject>().Where(game => game["name"].Value<string>().ToLower() == "moviestarplanet 2").Select(game => game["gameId"].Value<string>()).FirstOrDefault();
                    }
                }
                catch (Exception) { }
            });
        #endregion

        #region GetEndpointFunctions

        public static string GetLoginIdentity()
            => EndpointServices["loginidentity"];

        public static string GetProfileIdentity()
            => EndpointServices["profileidentity"];

        public static string GetEdgeProfile()
            => EndpointServices["edgeprofile"];

        public static string GetUgcCdn()
            => EndpointServices["ugccdn"];

        public static string GetCuratedContentItemTemplates()
            => EndpointServices["curatedcontentitemtemplates"];

        public static string GetGameMetaData()
            => EndpointServices["gamemetadata"];

        public static string GetProfileAttributes()
            => EndpointServices["profileattributes"];

        public static string GetBlindCdn()
            => EndpointServices["msp2-content-blind-cdn"];
        #endregion

        #region ApiFunctions
        public static async Task<string> GetProfileIdAsync()
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(needsAuth: true))
                    {
                        var profileRes = await wc.DownloadStringTaskAsync($"{GetProfileIdentity()}/v1/logins/{LoginId}/profiles?&pageSize=1&page=1&filter=region:{CountryServer}");

                        if(!(profileRes is null))
                            return JArray.Parse(profileRes)[0]["id"].Value<string>();
                    }

                    return null;
                }
                catch (Exception) { return null; }
            });

        public static async Task<string> GetPlayerGenderAsync()
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(needsAuth: true))
                    {
                        var profileAttrRes = await wc.DownloadStringTaskAsync($"{GetProfileAttributes()}/v1/profiles/{ProfileId}/games/{GameId}/attributes");

                        if(!(profileAttrRes is null))
                            return JObject.Parse(profileAttrRes)["additionalData"]["Gender"].Value<string>();
                    }

                    return null;
                }
                catch(Exception) { return null; }
            });

        public static async Task<JObject> GetAvatarDataAsync()
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(ContentTypes.AppJson, true))
                    {
                        var avatarRes = await wc.UploadDataTaskAsync($"{GetEdgeProfile()}/graphql", "POST", Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { query = @"
            query GetProfile($profileId: String!, $gameId:String!) {
               profile(profileId: $profileId) {
                    name

                    avatar(gameId: $gameId) {
					  id
                      full
                      face
                    }}}", variables = JsonConvert.SerializeObject(new { profileId = ProfileId, gameId = GameId }) })));

                        if(!(avatarRes is null))
                            return JObject.Parse(Encoding.UTF8.GetString(avatarRes))["data"]["profile"].Value<JObject>();
                    }

                    return null;
                }
                catch(Exception) { return null; }
            });

        public static async Task<bool> LoginConnectAsync(string actorName, string actorPassword)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(ContentTypes.AppFormUrlEncoded))
                    {
                        var loginRes = await wc.UploadValuesTaskAsync($"{GetLoginIdentity()}/connect/token", "POST", new NameValueCollection
                        {
                            { "client_id", "unity.client" },
                            { "client_secret", "secret" },
                            { "grant_type", "password" },
                            { "scope", "openid nebula offline_access" },
                            { "username", $"{CountryServer}|{actorName}" },
                            { "password", actorPassword },
                            { "acr_values", $"gameId:{GameId}" }
                        });

                        if(!(loginRes is null))
                        {
                            PlayerTokenData = TokenInfo.Parse(Encoding.UTF8.GetString(loginRes));
                            LoginId = JObject.Parse(PlayerTokenData.AccessToken.Split('.')[1].Base64DecodeEx())["loginId"].Value<string>();
                            ProfileId = await GetProfileIdAsync();
                            var avatarData = await GetAvatarDataAsync();

                            if(avatarData is null || !await RefreshTokenAsync())
                                return false;

                            PlayerName = avatarData["name"].Value<string>();
                            PlayerGender = await GetPlayerGenderAsync();

                            AvatarId = avatarData["avatar"]["id"].Value<string>();
                            AvatarFaceId = avatarData["avatar"]["face"].Value<string>();
                            AvatarFullId = avatarData["avatar"]["full"].Value<string>();
                        }
                    }

                    return !(PlayerTokenData is null) && !(LoginId is null) && !(ProfileId is null) && !(AvatarId is null);
                }
                catch(Exception) { return false; }
            });

        public static async Task<bool> RefreshTokenAsync()
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(ContentTypes.AppFormUrlEncoded))
                    {
                        wc.Headers[HttpRequestHeader.Authorization] = "Basic dW5pdHkuY2xpZW50OnNlY3JldA==";
                        var tokenRes = await wc.UploadValuesTaskAsync($"{GetLoginIdentity()}/connect/token", "POST", new NameValueCollection
                        {
                            { "grant_type", "refresh_token" },
                            { "refresh_token", PlayerTokenData.RefreshToken },
                            { "acr_values", $"gameId:{GameId} profileId:{ProfileId}" }
                        });

                        if(!(tokenRes is null))
                        {
                            PlayerTokenData = TokenInfo.Parse(Encoding.UTF8.GetString(tokenRes));
                            return true;
                        }
                    }

                    return false;
                }
                catch (Exception) { return false; }
            });

        public static async Task<JArray> GetCuratedItemsDataAsync(params string[] itemIds)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(ContentTypes.AppJsonList, true))
                    {
                        var itemRes = await wc.DownloadStringTaskAsync($"{GetCuratedContentItemTemplates()}/v2/item-templates/{string.Join(",", itemIds)}");

                        if(!(itemRes is null))
                            if(itemIds.Length == 1)
                                return new JArray(JObject.Parse(itemRes));
                            else
                                return JArray.Parse(itemRes);
                    }

                    return null;
                }
                catch(Exception) { return null; }
            });

        public static async Task<JArray> GetCuratedItemsDataAsync(params int[] itemIds)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(ContentTypes.AppJsonList, true))
                    {
                        var itemRes = await wc.DownloadStringTaskAsync($"{GetCuratedContentItemTemplates()}/v2/item-templates/{string.Join(",", itemIds)}");

                        if(!(itemRes is null))
                            if(itemIds.Length == 1)
                                return new JArray(JObject.Parse(itemRes));
                            else
                                return JArray.Parse(itemRes);
                    }

                    return null;
                }
                catch (Exception) { return null; }
            });

        public static async Task<JArray> GetCuratedItemsDataLookupAsync(params string[] itemAssets)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest(ContentTypes.AppJsonList, true))
                    {
                        var itemRes = await wc.DownloadStringTaskAsync($"{GetCuratedContentItemTemplates()}/v2/item-templates/lookup/{string.Join(",", itemAssets)}");

                        if(!(itemRes is null))
                            if(itemAssets.Length == 1)
                                return new JArray(JObject.Parse(itemRes));
                            else
                                return JArray.Parse(itemRes);
                    }

                    return null;
                }
                catch (Exception) { return null; }
            });

        public static async Task<Image> GetAvatarProfileSmallAsync(string profileUri = null)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest())
                    {
                        var faceBytes = await wc.DownloadDataTaskAsync($"{(profileUri is null ? GetAvatarFaceUrl() : $"{GetUgcCdn()}/{profileUri}")}");

                        if(!(faceBytes is null))
                            return Image.FromStream(new MemoryStream(faceBytes));
                    }

                    return null;
                }
                catch(Exception) { return null; }
            });

        public static async Task<byte[]> GetAvatarProfileSmallBytesAsync(string profileUri = null)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest())
                    {
                        var faceBytes = await wc.DownloadDataTaskAsync($"{(profileUri is null ? GetAvatarFaceUrl() : $"{GetUgcCdn()}/{profileUri}")}");

                        if(!(faceBytes is null))
                            return faceBytes;
                    }

                    return null;
                }
                catch (Exception) { return null; }
            });

        public static async Task<Image> GetAvatarProfileFullAsync(string profileUri = null)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest())
                    {
                        var fullBytes = await wc.DownloadDataTaskAsync($"{(profileUri is null ? GetAvatarFullUrl() : $"{GetUgcCdn()}/{profileUri}")}");

                        if(!(fullBytes is null))
                            return Image.FromStream(new MemoryStream(fullBytes));
                    }

                    return null;
                }
                catch (Exception) { return null; }
            });

        public static async Task<byte[]> GetAvatarProfileFullBytesAsync(string profileUri = null)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest())
                    {
                        var fullBytes = await wc.DownloadDataTaskAsync($"{(profileUri is null ? GetAvatarFullUrl() : $"{GetUgcCdn()}/{profileUri}")}");

                        if(!(fullBytes is null))
                            return fullBytes;
                    }

                    return null;
                }
                catch (Exception) { return null; }
            });

        public static async Task<byte[]> GetAssetPreviewBytesAsync(string assetName)
            => await Task.Run(async () =>
            {
                try
                {
                    using(var wc = InitClientRequest())
                        return await wc.DownloadDataTaskAsync($"{GetBlindCdn()}/addressables/webgl/snapshots/610/hd/{assetName}.bundle");
                }
                catch(Exception) { return null; }
            });
        #endregion 

    }
}
