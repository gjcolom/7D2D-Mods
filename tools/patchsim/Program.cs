using System.Xml.Linq;
using System.Xml.XPath;
// usage: patchsim <vanillaConfigDir> <outDir> <file1,file2,...> <modConfigDir>... ; prints per-op match counts
var vdir = args[0]; var outDir = args[1]; var files = args[2].Split(','); var mods = args.Skip(3).ToArray();
Directory.CreateDirectory(outDir);
foreach (var f in files) {
  var doc = XDocument.Load(Path.Combine(vdir, f), LoadOptions.SetLineInfo);
  foreach (var m in mods) {
    var pf = Path.Combine(m, f); if (!File.Exists(pf)) continue;
    var pdoc = XDocument.Load(pf, LoadOptions.SetLineInfo);
    var modName = Path.GetFileName(Path.GetDirectoryName(m.TrimEnd('/')));
    foreach (var op in pdoc.Root.Elements()) {
      var xp = (string)op.Attribute("xpath");
      if (xp == null) { Console.WriteLine($"[{modName}] {f}: skip <{op.Name}> (no xpath)"); continue; }
      List<XObject> hits;
      try { hits = ((IEnumerable<object>)doc.XPathEvaluate(xp)).Cast<XObject>().ToList(); }
      catch (Exception e) { Console.WriteLine($"[{modName}] {f}: XPATH ERROR {xp}: {e.Message}"); continue; }
      var line = ((System.Xml.IXmlLineInfo)op).LineNumber;
      string name = op.Name.LocalName;
      foreach (var h in hits) {
        switch (name) {
          case "append": if (h is XElement e1) e1.Add(op.Nodes().Select(Clone)); else if (h is XAttribute a1) a1.Value += op.Value.Trim(); break;
          case "prepend": ((XElement)h).AddFirst(op.Nodes().Select(Clone)); break;
          case "insertAfter": ((XElement)h).AddAfterSelf(op.Nodes().Select(Clone)); break;
          case "insertBefore": ((XElement)h).AddBeforeSelf(op.Nodes().Select(Clone)); break;
          case "remove": ((XElement)h).Remove(); break;
          case "set": if (h is XAttribute a2) a2.Value = op.Value.Trim(); else ((XElement)h).Value = op.Value; break;
          case "setattribute": ((XElement)h).SetAttributeValue((string)op.Attribute("name"), op.Value.Trim()); break;
          case "removeattribute": ((XAttribute)h).Remove(); break;
          case "csv": {
            var a = (XAttribute)h; char d = ((string)op.Attribute("delim") ?? ",")[0];
            var cur = a.Value.Split(d, StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).ToList();
            var vals = op.Value.Split(d, StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).Where(s=>s.Length>0);
            foreach (var v in vals) { if (((string)op.Attribute("op")).ToLower()=="add") { if (!cur.Contains(v, StringComparer.OrdinalIgnoreCase)) cur.Add(v); } else cur.RemoveAll(c=>string.Equals(c,v,StringComparison.OrdinalIgnoreCase)); }
            a.Value = string.Join(d, cur); break; }
          default: Console.WriteLine($"[{modName}] {f}:{line} UNSUPPORTED op {name}"); break;
        }
      }
      if (hits.Count == 0) Console.WriteLine($"[{modName}] {f}:{line} NO MATCH <{name} xpath=\"{xp}\">");
      else if (modName.Contains("zPatch")) Console.WriteLine($"[{modName}] {f}:{line} ok x{hits.Count} <{name}> {xp}");
    }
  }
  doc.Save(Path.Combine(outDir, f));
}
static XNode Clone(XNode n) => n is XElement e ? new XElement(e) : n is XText t ? new XText(t) : n is XComment c ? new XComment(c) : null;
