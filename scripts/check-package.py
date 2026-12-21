"""Inspect the packed SDK and compile public samples without contacting the API."""
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from tempfile import TemporaryDirectory
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = Path(sys.argv[1]).resolve()
VERSION = json.loads((ROOT / "package.json").read_text(encoding="utf-8"))["version"]
DOTNET = os.environ.get("DOTNET_HOST_PATH", "dotnet")


def build(project, config):
    subprocess.run([
        DOTNET, "build", str(project), "-c", "Release", "--warnaserror",
        "--configfile", str(config), "-p:UseSharedCompilation=false",
    ], cwd=ROOT, check=True)


def program(source):
    """Isolate top-level statements so each example compiles independently."""
    imports = re.findall(r"^using [\w.]+;$", source, re.MULTILINE)
    body = re.sub(r"^using [\w.]+;$", "", source, flags=re.MULTILINE)
    return "\n".join(imports) + """
internal static class Sample
{
    public static async Task Run(string[] args)
    {
""" + body + "\n    }\n}\n"


with TemporaryDirectory(dir=OUTPUT) as directory:
    work = Path(directory)
    config = work / "NuGet.Config"
    config.write_text("<configuration><packageSources><clear /></packageSources></configuration>", encoding="utf-8")
    with ZipFile(OUTPUT / f"Imazeo.{VERSION}.nupkg") as package:
        for name in ("README.md", "GUIDE.md", "CHANGELOG.md", "LICENSE",
                     "openapi/backend.json", "openapi/contract-meta.json"):
            assert package.read(name) == (ROOT / name).read_bytes(), f"Package mismatch in {name}"
        package.getinfo("lib/net8.0/Imazeo.xml")
        (work / "Imazeo.dll").write_bytes(package.read("lib/net8.0/Imazeo.dll"))

    projects = sorted((ROOT / "examples").glob("*/*.csproj"))
    assert projects, "No examples found"
    for project in projects:
        build(project, config)

    sources = [p.with_name("Program.cs").read_text(encoding="utf-8") for p in projects]
    for name in ("README.md", "GUIDE.md"):
        markdown = (ROOT / name).read_text(encoding="utf-8")
        snippets = re.findall(r"^```csharp\n(.*?)^```", markdown, re.MULTILINE | re.DOTALL)
        assert snippets, f"No C# samples in {name}"
        sources.extend(snippets)
    for index, source in enumerate(sources):
        code = f"namespace Example{index} {{\n" + program(source) + "}\n"
        (work / f"Example{index}.cs").write_text(code, encoding="utf-8")

    smoke = work / "Consumer.csproj"
    smoke.write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Imazeo"><HintPath>Imazeo.dll</HintPath></Reference>
  </ItemGroup>
</Project>""", encoding="utf-8")
    build(smoke, config)
    print(f"Verified Imazeo {VERSION} and compiled {len(sources)} examples against the packaged assembly.")
