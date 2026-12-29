using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace CUT
{
    internal sealed class ReleaseInfo
    {
        public string TagName = "";
        public string Name = "";
        public string Body = "";
        public string HtmlUrl = "";
        public string PublishedAt = "";
        public bool IsPreRelease;
        public string ExeAssetName = "";
        public string ExeDownloadUrl = "";
    }

    internal sealed class UpdateCheckResult
    {
        public bool Success;
        public bool HasUpdate;
        public string CurrentVersion = "";
        public ReleaseInfo Latest;
        public string ErrorMessage = "";
    }

    internal static class UpdateHelper
    {
        public static UpdateCheckResult CheckForUpdate(string currentVersion)
        {
            UpdateCheckResult result = new UpdateCheckResult
            {
                CurrentVersion = currentVersion ?? "1.0"
            };

            try
            {
                // 啟用 TLS 1.2（GitHub API 必要條件）
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
                catch { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(AppPaths.ReleasesApiUrl);
                req.Method = "GET";
                req.Accept = "application/vnd.github+json";
                req.UserAgent = "CUT-CustomUACTools/" + result.CurrentVersion;
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;

                string json;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    json = reader.ReadToEnd();
                }

                List<object> releases = MiniJson.Parse(json) as List<object>;
                if (releases == null || releases.Count == 0)
                {
                    result.Success = true;
                    result.HasUpdate = false;
                    return result;
                }

                ReleaseInfo best = null;
                foreach (object item in releases)
                {
                    Dictionary<string, object> obj = item as Dictionary<string, object>;
                    if (obj == null) continue;
                    if (GetBool(obj, "draft")) continue;

                    ReleaseInfo info = ParseRelease(obj);
                    if (string.IsNullOrEmpty(info.TagName)) continue;

                    if (best == null || CompareVersion(info.TagName, info.IsPreRelease, best.TagName, best.IsPreRelease) > 0)
                    {
                        best = info;
                    }
                }

                result.Success = true;
                result.Latest = best;
                if (best != null)
                {
                    bool curPre = result.CurrentVersion.IndexOf('-') >= 0;
                    result.HasUpdate = CompareVersion(best.TagName, best.IsPreRelease, result.CurrentVersion, curPre) > 0;
                }
            }
            catch (WebException ex)
            {
                result.Success = false;
                if (ex.Response is HttpWebResponse errResp)
                    result.ErrorMessage = "HTTP " + (int)errResp.StatusCode + " (" + errResp.StatusDescription + ")";
                else
                    result.ErrorMessage = ex.Message;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        private static ReleaseInfo ParseRelease(Dictionary<string, object> obj)
        {
            ReleaseInfo info = new ReleaseInfo
            {
                TagName = GetString(obj, "tag_name"),
                Name = GetString(obj, "name"),
                Body = GetString(obj, "body"),
                HtmlUrl = GetString(obj, "html_url"),
                IsPreRelease = GetBool(obj, "prerelease")
            };

            string rawDate = GetString(obj, "published_at");
            if (DateTime.TryParse(rawDate, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime dt))
                info.PublishedAt = dt.ToLocalTime().ToString("yyyy/MM/dd HH:mm");
            else
                info.PublishedAt = rawDate;

            if (obj.TryGetValue("assets", out object assetsObj) && assetsObj is List<object> assets)
            {
                foreach (object a in assets)
                {
                    Dictionary<string, object> aObj = a as Dictionary<string, object>;
                    if (aObj == null) continue;
                    string name = GetString(aObj, "name");
                    string url = GetString(aObj, "browser_download_url");
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(url))
                    {
                        info.ExeAssetName = name;
                        info.ExeDownloadUrl = url;
                        break;
                    }
                }
            }

            return info;
        }

        private static string GetString(Dictionary<string, object> obj, string key)
        {
            if (obj != null && obj.TryGetValue(key, out object val) && val != null)
                return val.ToString();
            return "";
        }

        private static bool GetBool(Dictionary<string, object> obj, string key)
        {
            if (obj != null && obj.TryGetValue(key, out object val) && val is bool b)
                return b;
            return false;
        }

        // 回傳 > 0 表示 a 比 b 新；正式版視為比同版號的 Pre-release 新（例如 1.0 > v1.0-beta）
        private static int CompareVersion(string tagA, bool preFlagA, string tagB, bool preFlagB)
        {
            ParseVersionParts(tagA, preFlagA, out int[] numsA, out bool isPreA, out string preA);
            ParseVersionParts(tagB, preFlagB, out int[] numsB, out bool isPreB, out string preB);

            for (int i = 0; i < 4; i++)
            {
                if (numsA[i] != numsB[i])
                    return numsA[i].CompareTo(numsB[i]);
            }

            if (isPreA != isPreB)
                return isPreA ? -1 : 1;

            return string.Compare(preA, preB, StringComparison.OrdinalIgnoreCase);
        }

        private static void ParseVersionParts(string raw, bool preFlag, out int[] nums, out bool isPre, out string preSuffix)
        {
            nums = new int[4];
            isPre = preFlag;
            preSuffix = "";

            string s = (raw ?? "").Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(1).Trim();

            int dash = s.IndexOf('-');
            if (dash >= 0)
            {
                isPre = true;
                preSuffix = s.Substring(dash + 1).Trim();
                s = s.Substring(0, dash).Trim();
            }

            string[] parts = s.Split('.');
            for (int i = 0; i < Math.Min(4, parts.Length); i++)
            {
                string digits = "";
                foreach (char c in parts[i])
                {
                    if (char.IsDigit(c)) digits += c;
                    else break;
                }
                if (int.TryParse(digits, out int v)) nums[i] = v;
            }
        }

        // 輕量內建 JSON 解析器（不需額外參考組件）
        private sealed class MiniJson
        {
            private readonly string _s;
            private int _i;

            private MiniJson(string s) { _s = s ?? ""; }

            public static object Parse(string json)
            {
                MiniJson p = new MiniJson(json);
                return p.ReadValue();
            }

            private void SkipWs()
            {
                while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
            }

            private object ReadValue()
            {
                SkipWs();
                if (_i >= _s.Length) return null;
                char c = _s[_i];
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == 't' && _s.Substring(_i).StartsWith("true")) { _i += 4; return true; }
                if (c == 'f' && _s.Substring(_i).StartsWith("false")) { _i += 5; return false; }
                if (c == 'n' && _s.Substring(_i).StartsWith("null")) { _i += 4; return null; }
                return ReadNumber();
            }

            private Dictionary<string, object> ReadObject()
            {
                Dictionary<string, object> map = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                _i++; // '{'
                SkipWs();
                if (_i < _s.Length && _s[_i] == '}') { _i++; return map; }

                while (_i < _s.Length)
                {
                    SkipWs();
                    string key = ReadString();
                    SkipWs();
                    if (_i < _s.Length && _s[_i] == ':') _i++;
                    object val = ReadValue();
                    map[key] = val;
                    SkipWs();
                    if (_i < _s.Length && _s[_i] == ',') { _i++; continue; }
                    if (_i < _s.Length && _s[_i] == '}') { _i++; break; }
                    break;
                }
                return map;
            }

            private List<object> ReadArray()
            {
                List<object> list = new List<object>();
                _i++; // '['
                SkipWs();
                if (_i < _s.Length && _s[_i] == ']') { _i++; return list; }

                while (_i < _s.Length)
                {
                    list.Add(ReadValue());
                    SkipWs();
                    if (_i < _s.Length && _s[_i] == ',') { _i++; continue; }
                    if (_i < _s.Length && _s[_i] == ']') { _i++; break; }
                    break;
                }
                return list;
            }

            private string ReadString()
            {
                StringBuilder sb = new StringBuilder();
                if (_i < _s.Length && _s[_i] == '"') _i++;
                while (_i < _s.Length)
                {
                    char c = _s[_i++];
                    if (c == '"') break;
                    if (c == '\\' && _i < _s.Length)
                    {
                        char esc = _s[_i++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_i + 4 <= _s.Length)
                                {
                                    string hex = _s.Substring(_i, 4);
                                    if (ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                                        sb.Append((char)code);
                                    _i += 4;
                                }
                                break;
                            default: sb.Append(esc); break;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            private object ReadNumber()
            {
                int start = _i;
                while (_i < _s.Length && "0123456789+-.eE".IndexOf(_s[_i]) >= 0) _i++;
                string token = _s.Substring(start, _i - start);
                if (long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l)) return l;
                if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) return d;
                return token;
            }
        }
    }
}