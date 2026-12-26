# DriveLab for SOLIDWORKS

Three independently selectable Windows x64 COM add-ins in one C# library. Change inputs to recalculate, save a text report, or generate new unsaved parts. The original document stays untouched.

| Add-in | Default example | Output |
| --- | --- | --- |
| Spur Pair | Module 2 mm, 20/40 teeth, 20 degrees, 30 N m at 1200 rpm | Two bored gears, 60 mm centers, 2:1, 1500 N tangential load |
| Shaft Sizing | 400 mm span, 1 kN central load, 80 N m | 29 mm solid shaft governed by the specified limits |
| Cycloidal Cam | 30 mm base radius, 12 mm lift, 120 degree rise and return, 300 rpm | Bored disc cam, 360 mm/s peak follower speed |

## Build and install

Use Windows x64, desktop SOLIDWORKS with its API redist folder and the .NET Framework 4.8 compiler. No NuGet packages required. Set a default part template with standard reference planes. Review scripts before running them.

1. Extract the source and open 64-bit PowerShell in its directory. Run `.\build.ps1` for compilation and numeric tests. For custom installations, adjust the default API path in build.ps1.
2. Close SOLIDWORKS. Run `.\setup.ps1` from an elevated 64-bit PowerShell in the same directory. It rebuilds, copies the library and local interop dependencies to Program Files/DriveLab, registers COM and adds three SOLIDWORKS registry entries. Keep the locally generated strong-name key private. It provides assembly identity only.
3. Restart SOLIDWORKS, open **Tools > Add-Ins**, select the DriveLab entries you need and use their DriveLab menus. Inputs accept a decimal point or comma without thousands separators. Save the report before creating parts. Large gear sketches can take several minutes.
4. Save the new parts individually. To assemble the pair, place parallel axes at the reported spacing. Align a tooth with the opposite space and add the appropriate gear mate. Re-run the generator to change inputs. Generated sketches are unconstrained snapshots.
5. To remove the add-ins close SOLIDWORKS and run `.\setup.ps1 -Uninstall` as administrator. Uninstall before replacing the build with one using a different key.

## Calculation notes

Dimensions use mm, loads N and stresses MPa internally. Torque inputs use N m. Angles in the formulas are radians.

### External spur gears

Standard full depth, zero profile shift. For module m, tooth count z and pressure angle a, pitch radius r = mz/2, base radius b = r cos(a), tip radius R = r + m and root radius f = r - 1.25m. With inv(t) = tan(t) - t, the flank half-angle at radius q is

    pi/(2z) - backlash/(4r) + inv(a) - inv(acos(b/q))

The pair shares the specified circular backlash equally. Each flank has 12 straight segments from max(b,f) to R. Root transitions use radial lines where needed. Tip and root arcs are polygonal. The conservative tooth minimum is ceil(2/sin²(a)). Nominal contact ratio sums sqrt(R²-b²) - r sin(a) for both gears and divides by pi m cos(a). Tangential force = input torque / pitch radius in consistent units. Radial force = tangential force times tan(a). Power and speed assume lossless transmission.

### Shaft

Simply supported, uniform section, steady torque T and central transverse load F. M = FL/4. Use the greatest required diameter from the three limits below and round up to a whole mm. E and G are converted from GPa to MPa.

    von Mises stress = 16 sqrt(4M² + 3T²)/(pi d³)
    center deflection = 4FL³/(3 pi E d⁴)
    twist = 32TL/(pi G d⁴)

Allowable stress is yield strength divided by the design factor. Small elastic deformation is assumed.

### Disc cam

Clockwise rotation with an inline knife-edge follower. For stroke h over angle beta and normalized progress u, displacement is h[u - sin(2 pi u)/(2 pi)]. Return uses negative stroke from high dwell. With constant angular speed w, differentiation gives

    velocity = h w [1 - cos(2 pi u)]/beta
    acceleration = 2 pi h w² sin(2 pi u)/beta²

Pressure angle is sampled every 0.1 degree using atan(abs(ds/dtheta)/(base radius + s)). The CAD contour samples every degree. Fractional dwell boundaries can fall between vertices.

## Verification and limits

Run `.\bin\Tests.exe --cad` after building to start SOLIDWORKS, create four default parts, rebuild, check for one solid per part and close the test parts. A failed operation may leave an unsaved document open. In SOLIDWORKS 2026 revision 34.5.4 the default shaft, cam, pinion and wheel passed this geometry test. The numerical suite includes finite differences, invalid inputs and angular ordering checks across 18–120 teeth at 20 degrees. COM registration was previewed with RegAsm. Installation and menu callbacks still need interactive validation.

For preliminary engineering only. Check independently before manufacture. No generated cutter fillets, interference simulation, gear strength rating, fatigue, stress concentrations, bearing compliance, critical speed or roller compensation are included. No vendor binaries are distributed.

## Code map

- Design.cs contains the calculation engine, profile sampling and input checks.
- Cad.cs translates millimeters to SOLIDWORKS API meters and makes the extrusions.
- Addins.cs defines the COM entry points, command groups and live calculation forms.
- Tests.cs runs numeric and optional CAD checks.

