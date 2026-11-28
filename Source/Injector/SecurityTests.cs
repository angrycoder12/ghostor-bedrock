using System;
using System.IO;
using System.Security.Cryptography;
internal static class InjectorSecurityTests {
    static void Check(bool value, string message) { if(!value) throw new Exception(message); }
    static int Main() {
        string path=Path.Combine(Path.GetTempPath(),"ghostor-integrity-"+Guid.NewGuid()+".bin");
        try {
            byte[] data={1,2,3,4}; File.WriteAllBytes(path,data); string digest;
            using(var sha=SHA256.Create()) digest=BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");
            using(var locked=DllIntegrity.OpenVerified(path,digest)) {
                Check(locked.Position==0,"Verified stream must be rewound");
                bool refused=false;
                try { using(var writer=new FileStream(path,FileMode.Open,FileAccess.Write,FileShare.ReadWrite)) {} }
                catch(IOException) { refused=true; }
                Check(refused,"Verification handle must deny concurrent writers");
                using(var reader=File.OpenRead(path)) Check(reader.ReadByte()==1,"Loader must still be able to read");
            }
            File.WriteAllBytes(path,new byte[]{9});
            bool mismatch=false;
            try { using(var invalid=DllIntegrity.OpenVerified(path,digest)) {} }
            catch(IOException) { mismatch=true; }
            Check(mismatch,"Modified DLL must fail hash verification");
            using(var writer=File.OpenWrite(path)) writer.WriteByte(8); // Failure must release handle.
            Check(Loader.IsClientModule("GhostorClient.dll",@"C:\other\GhostorClient.dll",@"C:\client\GhostorClient.dll"),"Relocated duplicate must be rejected");
            Check(Loader.IsClientModule("ghostorclient.DLL","other","requested"),"Case-insensitive duplicate detection");
            Check(Loader.IsClientModule("BedrockUtilityFramework.Xray.dll","other","requested"),"Upstream duplicate must be rejected");
            Check(!Loader.IsClientModule("kernel32.dll","other","requested"),"System DLL must not match");
            Check(GhostorForm.SameSession(123,123),"Original process identity must match");
            Check(!GhostorForm.SameSession(123,456),"Reused process ID must be rejected");
            Console.WriteLine("PASS: hash mismatch rejection, write exclusion, handle cleanup and duplicate DLL detection");return 0;
        } finally { File.Delete(path); }
    }
}
