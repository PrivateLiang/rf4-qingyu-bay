using Rf4Hub;

var root = args[0];
var library = Path.Combine(root, "Hub", "Library");
if (Directory.Exists(library)) throw new InvalidOperationException("Use a new library.");
using var vault = new Vault(library);
string? last = null;
Work work = new(p => { if (last != p.Stage) Console.WriteLine(last = p.Stage); });
var revision = new BuildRevision(args[1], "2026-12-17", "OFCM #100 · source build",
    "v0.1.13", "97d95121be2724dc0bca185eca5158e42c9a9227", "4.0.25034", "0.9.0", "1.27.3");
vault.State.Revisions.Add(revision);
var client = vault.ImportFramework(Path.Combine(root, "OFCM", "artifacts", "LocalOnly"), work);
var zip = vault.ImportMod(args[2], work);
var stock = await vault.Download(revision.Stock, work);
var server = await vault.BuildEnhanced(stock.Id, args.ElementAtOrDefault(3), work, revision);
if (client.Version != revision.Api || server.ServerApi != revision.Api ||
    zip.Mod?.Id != "fieldlab.qingyu" || zip.Mod.Version != "0.7.0")
    throw new InvalidOperationException("Unexpected package version.");
Console.WriteLine($"{zip.Mod.Id} {zip.Mod.Version} / OFCM {client.Version} / {server.Version}");
