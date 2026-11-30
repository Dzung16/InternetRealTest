using System;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace ModLicensing
{
    // Random per-install ID: does not collect a hardware fingerprint.
    public sealed class LicenseClient
    {
        private readonly string apiBase, product, deviceId;
        public LicenseClient(string apiBaseUrl, string productId)
        {
            apiBase = apiBaseUrl.TrimEnd('/');
            product = productId;
            deviceId = LoadOrCreateDeviceId();
        }
        public bool Activate(string key, out string error) { return Send("/v1/activate", key, out error); }
        public bool Validate(string key, out string error) { return Send("/v1/validate", key, out error); }
        private bool Send(string route, string key, out string error)
        {
            error = "network_unavailable";
            try {
                string payload = new JavaScriptSerializer().Serialize(new { key=key, product=product, deviceId=deviceId });
                var req=(HttpWebRequest)WebRequest.Create(apiBase+route);
                req.Method="POST"; req.ContentType="application/json"; req.Timeout=8000; req.ReadWriteTimeout=8000;
                byte[] data=Encoding.UTF8.GetBytes(payload); req.ContentLength=data.Length;
                using(var s=req.GetRequestStream()) s.Write(data,0,data.Length);
                using(var res=(HttpWebResponse)req.GetResponse())
                using(var reader=new StreamReader(res.GetResponseStream())) {
                    var result=new JavaScriptSerializer().Deserialize<LicenseResponse>(reader.ReadToEnd());
                    error=result.error??""; return result.valid;
                }
            } catch(WebException ex) {
                if(ex.Response!=null) using(var reader=new StreamReader(ex.Response.GetResponseStream())) {
                    var result=new JavaScriptSerializer().Deserialize<LicenseResponse>(reader.ReadToEnd());
                    error=result.error??"license_denied";
                }
                return false;
            } catch { error="license_check_failed"; return false; }
        }
        private string LoadOrCreateDeviceId()
        {
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Dzung16",product);
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"device.id");
            if(File.Exists(path)) { Guid g; if(Guid.TryParse(File.ReadAllText(path).Trim(),out g)) return g.ToString("N"); }
            string id=Guid.NewGuid().ToString("N"); File.WriteAllText(path,id); return id;
        }
        private sealed class LicenseResponse { public bool valid {get;set;} public string error {get;set;} }
    }
}
