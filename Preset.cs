using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace QuickPresets
{
    internal sealed class Preset
    {
        const int Limit = 256;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        internal readonly bool Maps;
        // Native IDs are stable even if the menu is reordered. Store 256 item bits and 32 category bits.
        internal readonly byte[] Bits = new byte[36];
        internal bool RandomOrder;
        internal int SpawnRate;
        internal string Summary
        {
            get
            {
                if (Maps) return RandomOrder ? "随机" : "顺序";
                return SpawnRate == 1 ? "高" : SpawnRate == 2 ? "关闭" : SpawnRate == 3 ? "低" : "普通";
            }
        }
        internal string Name;
        internal string FilePath;

        internal bool Matches(Preset live)
        {
            if (live == null || Maps != live.Maps) return false;
            if (Maps ? RandomOrder != live.RandomOrder : SpawnRate != live.SpawnRate) return false;
            for (int i = 0; i < Bits.Length; i++)
                if (Bits[i] != live.Bits[i]) return false;
            return true;
        }

        internal Preset(bool maps, string name)
        {
            Maps = maps;
            Name = ValidName(name);
        }

        internal static string ValidName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Length > 32 || Array.Exists(name.ToCharArray(), char.IsControl))
                throw new ArgumentException("名称需为 1 到 32 个字符，不能换行。");
            Utf8.GetByteCount(name);
            return name;
        }

        internal bool On(int id) { return (Bits[id >> 3] & (1 << (id & 7))) != 0; }

        internal void Set(int id, bool enabled)
        {
            if (enabled) Bits[id >> 3] |= (byte)(1 << (id & 7));
            else Bits[id >> 3] &= (byte)~(1 << (id & 7));
        }

        static void Check(bool valid)
        {
            if (!valid) throw new FormatException("预设码损坏、过大或格式不支持。");
        }

        static string Prefix(bool maps) { return maps ? "SFP-M2:" : "SFP-D2:"; }

        static byte[] Digest(byte[] bytes)
        {
            using (var sha = new SHA256Managed()) return sha.ComputeHash(bytes, 8, bytes.Length - 8);
        }

        internal string Encode()
        {
            using (var stream = new MemoryStream())
            {
                stream.Write(new byte[8], 0, 8);
                var w = new BinaryWriter(stream, Utf8);
                w.Write(Maps);
                Check(Maps || (SpawnRate >= 0 && SpawnRate <= 3));
                w.Write((byte)(Maps ? (RandomOrder ? 1 : 0) : SpawnRate));
                w.Write(Bits);
                w.Write(ValidName(Name));
                w.Flush();
                byte[] bytes = stream.ToArray();
                Check(bytes.Length <= Limit);
                Array.Copy(Digest(bytes), bytes, 8);
                return Prefix(Maps) + Convert.ToBase64String(bytes);
            }
        }

        internal static Preset Decode(string code, bool maps)
        {
            Check(code != null && code.Length <= 2 * Limit);
            code = code.Trim();
            if (code.StartsWith(Prefix(!maps), StringComparison.Ordinal))
                throw new ArgumentException(maps ? "这是掉落码，请切换到掉落页导入。" : "这是地图码，请切换到地图页导入。");
            string prefix = Prefix(maps);
            Check(code.StartsWith(prefix, StringComparison.Ordinal));
            byte[] bytes = Convert.FromBase64String(code.Substring(prefix.Length));
            Check(bytes.Length > 8 && bytes.Length <= Limit);
            byte[] hash = Digest(bytes);
            for (int i = 0; i < 8; i++) Check(hash[i] == bytes[i]);
            using (var input = new MemoryStream(bytes, 8, bytes.Length - 8))
            using (var r = new BinaryReader(input, Utf8))
            {
                Check(r.ReadByte() == (maps ? 1 : 0));
                byte option = r.ReadByte();
                Check(option <= (maps ? 1 : 3));
                byte[] bits = r.ReadBytes(36);
                Check(bits.Length == 36);
                var result = new Preset(maps, r.ReadString()) {
                    RandomOrder = maps && option == 1, SpawnRate = maps ? 0 : option
                };
                Array.Copy(bits, result.Bits, bits.Length);
                Check(input.Position == input.Length);
                return result;
            }
        }
    }

    internal sealed class Library
    {
        readonly string folder;
        readonly bool maps;
        internal readonly List<Preset> Items = new List<Preset>();

        internal Library(string root, bool maps)
        {
            this.maps = maps;
            folder = Path.Combine(root, maps ? "Maps" : "Drops");
        }

        internal int Load(Action<string> warn)
        {
            Directory.CreateDirectory(folder);
            Items.Clear();
            int skipped = 0;
            foreach (string path in Directory.GetFiles(folder, "*.sfp"))
            {
                try
                {
                    if (new FileInfo(path).Length > 512) throw new FormatException();
                    var item = Preset.Decode(File.ReadAllText(path), maps);
                    item.FilePath = path;
                    Items.Add(item);
                }
                catch (Exception ex) { skipped++; warn(path + " " + ex.Message); }
            }
            Sort();
            return skipped;
        }

        void Sort() { Items.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name)); }

        internal void Save(Preset value, Preset previous = null)
        {
            if (value.Maps != maps || (previous != null && !Items.Contains(previous))) throw new ArgumentException();
            value.Name = Preset.ValidName(value.Name);
            if (Items.Exists(p => p != previous && StringComparer.OrdinalIgnoreCase.Equals(p.Name, value.Name)))
                throw new ArgumentException("本页已有同名预设，请换个名称。");
            string path = previous == null ? Path.Combine(folder, Guid.NewGuid().ToString("N") + ".sfp") : previous.FilePath;
            string temp = path + ".tmp";
            try
            {
                File.WriteAllText(temp, value.Encode());
                if (previous == null) File.Move(temp, path);
                else File.Replace(temp, path, null);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            value.FilePath = path;
            if (previous != null) Items.Remove(previous);
            Items.Add(value);
            Sort();
        }

        internal void Delete(Preset item)
        {
            if (!Items.Contains(item)) return;
            File.Delete(item.FilePath);
            Items.Remove(item);
        }
    }
}
