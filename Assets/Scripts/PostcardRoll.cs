using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Shiosai
{
    // Local prints belong to the current passenger. Only the directory key
    // goes in preferences. Cloud sync and journey saves never contain photos.
    public sealed class PostcardRoll
    {
        public readonly string Folder;
        readonly Dictionary<string,byte[]> memory;
        int bytes;

        PostcardRoll()=>memory=new Dictionary<string,byte[]>();
        public static PostcardRoll Temporary()=>new();

        public PostcardRoll(string root,string key)
        {
            if(string.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root) || !Guid.TryParseExact(key,"N",out var guid))
                throw new ArgumentException("Invalid album");
            Folder=Path.Combine(root,"Postcards",guid.ToString("N"));
        }

        public static bool OwnPrint(string file)
        {
            string name=Path.GetFileName(file);
            return name.Length==60 && name.StartsWith("NSJ_",StringComparison.Ordinal) &&
                name.EndsWith(".png",StringComparison.Ordinal) && name[23]=='_' &&
                DateTime.TryParseExact(name.Substring(4,19),"yyyyMMddHHmmssfffff",CultureInfo.InvariantCulture,
                    DateTimeStyles.None,out _) && Guid.TryParseExact(name.Substring(24,32),"N",out _);
        }

        public string[] Index()
        {
            if(memory!=null)
            {
                string[] names;
                lock(memory)names=new List<string>(memory.Keys).ToArray();
                Array.Sort(names,StringComparer.Ordinal);
                Array.Reverse(names);
                return names;
            }
            if(!Directory.Exists(Folder))return Array.Empty<string>();
            var files=new List<string>();
            foreach(string path in Directory.EnumerateFiles(Folder,"NSJ_*.png"))
                if(OwnPrint(path))files.Add(Path.GetFileName(path));
            files.Sort((a,b)=>StringComparer.Ordinal.Compare(b,a));
            return files.ToArray();
        }

        public byte[] Read(string name)
        {
            if(!OwnPrint(name) || Path.GetFileName(name)!=name)throw new InvalidDataException();
            if(memory!=null)
            {
                lock(memory)
                {
                    if(!memory.TryGetValue(name,out var photo))throw new FileNotFoundException();
                    return (byte[])photo.Clone();
                }
            }
            string path=Path.Combine(Folder,name);
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            using var reader=new BinaryReader(File.OpenRead(path));
            long length=reader.BaseStream.Length;
            if(length<64 || length>12*1024*1024)throw new InvalidDataException();
            // Only allow our fixed 1920 x 1280, eight-bit RGBA PNG layout.
            byte[] expected={137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,7,128,0,0,5,0,8,6};
            foreach(byte value in expected)if(reader.ReadByte()!=value)throw new InvalidDataException();
            reader.BaseStream.Position=0;
            byte[] bytes=reader.ReadBytes((int)length);
            if(bytes.Length!=length)throw new EndOfStreamException();
            return bytes;
        }

        public string Save(byte[] png,DateTime utc)
        {
            if(png==null || png.Length==0)throw new InvalidDataException();
            string id=utc.ToString("yyyyMMddHHmmssfffff",CultureInfo.InvariantCulture)+"_"+Guid.NewGuid().ToString("N");
            if(memory!=null)
            {
                // Development runs on a worker thread. Bound the session's
                // storage and report a full roll without losing older prints.
                lock(memory)
                {
                    if(png.Length>32*1024*1024-bytes)throw new IOException("Temporary album full");
                    string name="NSJ_"+id+".png";
                    memory.Add(name,(byte[])png.Clone());
                    bytes+=png.Length;
                    return name;
                }
            }
            Directory.CreateDirectory(Folder);
            string file=Path.Combine(Folder,"NSJ_"+id+".png");
            string temp=file+".part";
            bool created=false;
            try
            {
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    created=true;
                    output.Write(png,0,png.Length);
                }
                File.Move(temp,file);
            }
            catch
            {
                if(created)File.Delete(temp);
                throw;
            }
            return Path.GetFileName(file);
        }
    }
}
