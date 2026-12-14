# Realism Common Lib Server

SPT 4.1 server mod for Realism's item stats. At startup it loads the item templates (the mod's own in `templates/`, then the user's in `user_templates/`) and writes their stats into each item's `_props`. The client reads them through the fields added by `spt-realism-common-lib-prepatch`.

For adding your own templates, see [user_templates/README.md](user_templates/README.md).

## Building

**Requirements:** the [.NET 10 SDK](https://dotnet.microsoft.com/download) and an SPT 4.1.x install.

### Get the dependencies

Clone these repos into the same parent folder as this one, keeping their folder names:

- [spt-realism-common-lib-schema](https://github.com/space-commits/spt-realism-common-lib-schema)

```
<any folder>\
  SptPath.user.props
  spt-realism-common-lib-server\
  spt-realism-common-lib-schema\
```

### Set `SptDir`

`SptDir` is the SPT install folder. The build reads the game, BepInEx and SPT assemblies from it.

The easiest way is a `SptPath.user.props` file in the parent folder, next to the repos. It applies to every repo in that folder:

```xml
<Project>
  <PropertyGroup>
    <SptDir>C:\Games\SPT</SptDir>
  </PropertyGroup>
</Project>
```

Other ways, which take priority over the file:
- an `SptDir` environment variable;
- on the command line: `dotnet build -p:SptDir="C:\Games\SPT"`.

You can also put `SptPath.user.props` in this repo's folder (it's gitignored). If your SPT server isn't in `SptDir\SPT_Runtime`, also set `SptServerDir` to the folder with `SPT.Server.exe`.

### Copy builds into your SPT install (optional)

By default a build only writes to this repo's `bin` folder. To have it copied into your SPT install too, add `<DeployToSpt>true</DeployToSpt>` to `SptPath.user.props`, or pass `-p:DeployToSpt=true`. Close the game and the SPT server first, or the copy fails on locked files.

### Build

```powershell
dotnet build -c Release
```

With `DeployToSpt`, the build copies the DLL and `templates/` into `user\mods\spt-realism-common-lib-server` in your SPT server folder. It creates `user_templates/` there once and never overwrites it.
