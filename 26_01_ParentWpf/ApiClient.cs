using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Animation;

namespace _26_01_ParentWpf
{
    public sealed class ApiClient
    {

        private readonly HttpClient _http; // HTTPクライアント
        private readonly string _tokenList;
        private readonly string _tokenInspect;

        public ApiClient(string tokenList, string tokenInspect)
        {
            _tokenList = tokenList; // トークン（UI更新用）
            _tokenInspect = tokenInspect; // トークン（検査開始用）

            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) }; // HTTPクライアントを初期化
        }


        // 親→子：一覧更新（POST / bodyなし）
        public async Task<PresetListResponseDto> FetchPresetListAsync(string url)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                req.Headers.Add("X-CEIS-Token", _tokenList); // カスタムヘッダーにトークンを追加
                req.Content = new StringContent("", Encoding.UTF8, "application/json"); // 空のJSONボディを設定

                // HTTPリクエストを送信
                using (var res = await _http.SendAsync(req).ConfigureAwait(false))
                {
                    var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false); // レスポンスボディを読み込み

                    // JSONをデシリアライズ
                    if (!res.IsSuccessStatusCode)
                    {
                        throw new Exception($"HTTP Error: {res.StatusCode}\n{json}"); // エラーステータスの場合は例外をスロー
                    }

                    return JsonConvert.DeserializeObject<PresetListResponseDto>(json); // デシリアライズして返す

                }
            }

        }

        // 親→子：検査開始（JSON）
        public async Task<InspectStartResponseDto> StartInspectAsync(string url, InspectStartRequestDto dto)
        {

            var jsonReq = JsonConvert.SerializeObject(dto); // DTOをJSONにシリアライズ

            // HTTPリクエストを作成
            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                req.Headers.Add("X-CEIS-Token", _tokenInspect); // 検査用 カスタムヘッダーにトークンを追加
                req.Content = new StringContent(jsonReq, Encoding.UTF8, "application/json");

                // HTTPリクエストを送信
                using (var res = await _http.SendAsync(req).ConfigureAwait(false))
                {
                    var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false); // レスポンスボディを読み込み

                    if(!res.IsSuccessStatusCode)
                    {
                        throw new Exception($"HTTP Error: {res.StatusCode}\n{json}"); // エラーステータスの場合は例外をスロー
                    }

                    return JsonConvert.DeserializeObject<InspectStartResponseDto>(json); // デシリアライズして返す

                }

            }
        }

    }
}
