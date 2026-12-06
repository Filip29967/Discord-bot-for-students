using System.Security.Cryptography;
using System.Buffers.Text;
using System.Text;

namespace ProjektOI;

public class DataEncryptor
{
    
    private byte[] key;

    public DataEncryptor(JSONReader jsonReader)
    {
        key = Base64Url.DecodeFromChars(jsonReader.Key);
        if(key.Length != 32) //zla dlugosc klucza musi byc 32
        {
            throw new ArgumentException("Key must be 32 bytes long.");
        }
    }

    public string Encrypt(string text)
    {
       using var aes = Aes.Create();
       aes.Key = key;
       
       aes.GenerateIV(); //random initialization vector
       
       using var msEncrypt = new MemoryStream();
       
       msEncrypt.Write(aes.IV, 0, aes.IV.Length);
       
       using var encrytpor = aes.CreateEncryptor();
       using var csEncrypt = new CryptoStream(msEncrypt, encrytpor, CryptoStreamMode.Write);
       
       byte[] textBytes = Encoding.UTF8.GetBytes(text);
       
       csEncrypt.Write(textBytes, 0, textBytes.Length);
       csEncrypt.FlushFinalBlock();
       
       return Convert.ToBase64String(msEncrypt.ToArray());
    }
    
    public string Decrypt(string encryptedText)
    {
        byte[] encryptedTextBytes = Convert.FromBase64String(encryptedText);
        if(encryptedTextBytes.Length < 32)
        {
            throw new ArgumentException("Invalid encrypted text lenght.");
        }
        using var aes = Aes.Create();
        aes.Key = key;
        byte[] iv = new byte[16];
        Array.Copy(encryptedTextBytes, 0,iv,0, 16);
        aes.IV = iv;
        using var decryptor = aes.CreateDecryptor();
        using var msDecrypt = new MemoryStream(encryptedTextBytes, 16, encryptedTextBytes.Length - 16);
        using var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read);
        using var srDecrypt = new StreamReader(csDecrypt);
        return srDecrypt.ReadToEnd();
    }
    
}