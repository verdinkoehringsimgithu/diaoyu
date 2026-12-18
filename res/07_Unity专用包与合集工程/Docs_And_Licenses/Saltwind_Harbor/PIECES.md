# Saltwind Harbor — piece list (76 models, 184,068 triangles at LOD0)

Size = bounding box in metres (X × Y × height). LOD1 = second mesh in the same FBX (Unity builds the LOD Group on import).
Collider: hull = simple convex `_COL` mesh, trunk = cylinder `_COL`, mesh = exact MeshCollider added by the editor script, none = decorative.

## Dock (7)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Dock_Straight_2m` | Dock straight 2 m | 1,818 | 256 | hull | 2.1 × 2.0 × 2.38 | deck |
| `SW_Dock_End_Ladder_2m` | Dock end + ladder 2 m | 2,592 | 468 | hull | 2.13 × 2.13 × 2.75 | deck |
| `SW_Dock_Platform_4m` | Dock platform 4 m | 3,430 | 492 | hull | 4.1 × 4.01 × 2.5 | deck |
| `SW_Dock_Stairs` | Dock stairs to water | 2,324 | 452 | hull | 1.57 × 1.88 × 2.95 | deck |
| `SW_Dock_Railing_2m` | Dock railing 2 m | 912 | 176 | hull | 2.04 × 0.15 × 1.04 | base |
| `SW_Dock_Bollard` | Iron bollard | 782 | 204 | hull | 0.5 × 0.5 × 0.56 | base |
| `SW_Dock_Piling_Cluster` | Mooring piles | 954 | 240 | hull | 0.84 × 0.82 × 3.2 | deck |

## Quay (3)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Quay_Wall_4m` | Stone quay wall 4 m | 5,906 | 788 | hull | 4.0 × 1.82 × 2.21 | top |
| `SW_Quay_Corner_2m` | Stone quay corner | 5,654 | 708 | hull | 2.11 × 2.12 × 2.21 | top |
| `SW_Quay_Stairs_4m` | Quay wall + steps | 8,527 | 1052 | hull | 4.0 × 2.71 × 2.47 | top |

## Building (8)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Bld_Boathouse` | Red boathouse | 8,750 | 2358 | hull | 5.02 × 7.32 × 4.93 | base |
| `SW_Bld_Cottage_Red` | Red cottage | 9,998 | 2522 | hull | 4.62 × 5.81 × 5.14 | base |
| `SW_Bld_Cottage_Turf` | Turf-roof cottage | 10,122 | 2670 | hull | 4.81 × 5.4 × 4.9 | base |
| `SW_Bld_Cottage_White` | White cottage | 10,374 | 2614 | hull | 4.42 × 5.2 × 5.07 | base |
| `SW_Bld_Harbour_Inn` | Harbour inn (2 storeys) | 20,002 | 5138 | hull | 6.42 × 8.06 × 7.8 | base |
| `SW_Bld_Net_Shed` | Open net shed | 4,252 | 1070 | hull | 3.61 × 2.85 × 2.63 | base |
| `SW_Bld_Market_Stall` | Fish market stall | 3,718 | 1108 | hull | 2.8 × 1.74 × 2.69 | base |
| `SW_Bld_Lighthouse` | Lighthouse | 8,790 | 1718 | hull | 4.15 × 4.16 × 14.26 | base |

## Modular (6)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Mod_Wall_2m` | Wall module 2 m | 308 | — | hull | 2.0 × 0.23 × 2.8 | base |
| `SW_Mod_Wall_Window_2m` | Wall + window 2 m | 1,144 | 312 | hull | 2.0 × 0.35 × 2.8 | base |
| `SW_Mod_Wall_Door_2m` | Wall + door 2 m | 1,090 | 276 | hull | 2.0 × 0.65 × 2.85 | base |
| `SW_Mod_Corner_Post` | Corner post | 88 | — | hull | 0.3 × 0.3 × 2.88 | base |
| `SW_Mod_Roof_2m` | Roof module 2 m | 308 | — | hull | 2.02 × 1.78 × 1.53 | base |
| `SW_Mod_Floor_2m` | Floor module 2 m | 352 | — | hull | 1.99 × 2.0 × 0.08 | top |

## Boat (5)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Boat_Rowboat` | Rowboat | 3,172 | 588 | hull | 3.92 × 1.41 × 0.73 | waterline |
| `SW_Boat_Rowboat_Flipped` | Rowboat on trestles | 3,264 | 596 | hull | 3.6 × 1.41 × 1.0 | base |
| `SW_Boat_Fishing` | Fishing boat | 6,804 | 1614 | hull | 6.58 × 2.52 × 5.5 | waterline |
| `SW_Boat_Sailboat` | Sailboat | 3,622 | 694 | hull | 5.82 × 2.01 × 8.3 | waterline |
| `SW_Boat_Oars` | Pair of oars | 544 | — | hull | 2.68 × 0.41 × 0.07 | base |

## Prop (27)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Prop_Crate` | Crate | 924 | 252 | hull | 0.62 × 0.51 × 0.47 | base |
| `SW_Prop_Crate_Fish` | Fish crate on ice | 1,384 | 400 | hull | 0.71 × 0.49 × 0.25 | base |
| `SW_Prop_Crate_Stack` | Crate stack | 4,156 | 1156 | hull | 1.53 × 1.24 × 0.94 | base |
| `SW_Prop_Barrel` | Barrel | 624 | — | hull | 0.66 × 0.64 × 0.85 | base |
| `SW_Prop_Barrel_Fish` | Barrel of fish | 1,432 | 411 | hull | 0.66 × 0.64 × 0.87 | base |
| `SW_Prop_Barrel_Group` | Barrel group | 2,796 | 767 | hull | 1.79 × 1.49 × 0.9 | base |
| `SW_Prop_Lobster_Trap` | Lobster trap | 2,148 | 428 | hull | 1.07 × 0.58 × 0.29 | base |
| `SW_Prop_Lobster_Trap_Stack` | Lobster trap stack | 6,196 | 1228 | hull | 1.09 × 1.15 × 0.58 | base |
| `SW_Prop_Buoy_Marker` | Marker buoy (glowing) | 490 | — | hull | 0.96 × 0.94 × 1.97 | waterline |
| `SW_Prop_Float_Cluster` | Hanging floats | 656 | — | hull | 0.52 × 0.77 × 1.53 | hang_point |
| `SW_Prop_Net_Pile` | Fishing net pile | 952 | 516 | hull | 1.96 × 1.05 × 0.4 | base |
| `SW_Prop_Anchor` | Anchor | 2,780 | 460 | hull | 1.39 × 0.2 × 1.73 | base |
| `SW_Prop_LifeRing_Post` | Life ring on post | 468 | — | hull | 0.59 × 0.24 × 1.54 | base |
| `SW_Prop_Rope_Coil` | Rope coil | 436 | — | hull | 0.86 × 0.49 × 0.23 | base |
| `SW_Prop_Street_Lamp` | Harbour lamp (glowing) | 640 | — | hull | 0.91 × 0.43 × 2.65 | base |
| `SW_Prop_Bench` | Bench | 484 | — | hull | 1.6 × 0.54 × 0.95 | base |
| `SW_Prop_Signpost` | Signpost | 364 | — | hull | 1.17 × 1.2 × 2.25 | base |
| `SW_Prop_Drying_Rack` | Fish drying rack | 3,088 | 876 | hull | 3.0 × 1.28 × 2.02 | base |
| `SW_Prop_Hand_Cart` | Fish hand cart | 3,244 | 862 | hull | 1.98 × 1.04 × 0.99 | base |
| `SW_Prop_Bucket` | Bucket | 262 | — | hull | 0.36 × 0.36 × 0.51 | base |
| `SW_Prop_Sack_Pile` | Sack pile | 360 | — | hull | 1.23 × 0.63 × 0.58 | base |
| `SW_Prop_Rod_Rack` | Fishing rods + tackle box | 900 | 164 | hull | 1.41 × 0.52 × 2.41 | base |
| `SW_Prop_Crane` | Wooden harbour crane | 1,596 | 389 | hull | 3.8 × 1.0 × 4.0 | base |
| `SW_Prop_Firepit` | Firepit (glowing) | 656 | — | hull | 1.16 × 1.13 × 0.51 | base |
| `SW_Prop_Fish` | Fish | 86 | — | hull | 0.56 × 0.16 × 0.04 | base |
| `SW_Prop_Seagull` | Seagull (standing) | 276 | — | hull | 0.63 × 0.22 × 0.35 | base |
| `SW_Prop_Seagull_Flying` | Seagull (flying) | 224 | — | hull | 0.49 × 1.2 × 0.27 | centre |

## Nature (15)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Nat_Pine_Tall` | Pine tall | 367 | — | trunk | 3.74 × 3.76 × 7.61 | base |
| `SW_Nat_Pine_Small` | Pine small | 251 | — | trunk | 2.29 × 2.33 × 3.44 | base |
| `SW_Nat_Pine_Cluster` | Pine cluster | 927 | 450 | trunk | 5.41 × 4.22 × 7.1 | base |
| `SW_Nat_Birch` | Birch | 1,108 | 388 | trunk | 2.51 × 2.4 × 5.18 | base |
| `SW_Nat_Round_Tree` | Round tree | 472 | — | trunk | 3.5 × 3.21 × 4.46 | base |
| `SW_Nat_Bush` | Flowering bush | 420 | — | none | 1.61 × 1.33 × 0.86 | base |
| `SW_Nat_Grass_Tuft` | Grass tuft | 32 | — | none | 0.44 × 0.36 × 0.5 | base |
| `SW_Nat_Reeds` | Reeds | 172 | — | none | 0.63 × 0.66 × 1.49 | base |
| `SW_Nat_Flowers` | Wildflowers | 360 | — | none | 0.64 × 0.53 × 0.44 | base |
| `SW_Nat_Rock_Large` | Rock large | 320 | — | hull | 3.77 × 2.89 × 2.1 | base |
| `SW_Nat_Rock_Medium` | Rock medium | 320 | — | hull | 1.69 × 1.54 × 0.81 | base |
| `SW_Nat_Rock_Small` | Rock small | 80 | — | none | 0.77 × 0.59 × 0.33 | base |
| `SW_Nat_Rock_Cluster` | Rock cluster | 980 | 260 | hull | 2.71 × 2.22 × 1.04 | base |
| `SW_Nat_Islet` | Pine islet | 1,280 | 452 | hull | 8.5 × 6.29 × 7.3 | waterline |
| `SW_Nat_Driftwood` | Driftwood | 76 | — | hull | 2.25 × 0.88 × 0.38 | base |

## Terrain (5)

| Prefab | Description | Tris LOD0 | LOD1 | Collider | Size (m) | Pivot |
|---|---|---:|---:|---|---|---|
| `SW_Tile_Grass_4m` | Grass tile 4 m | 208 | — | mesh | 4.0 × 4.0 × 0.71 | top |
| `SW_Tile_Sand_4m` | Sand tile 4 m | 208 | — | mesh | 4.0 × 4.0 × 0.64 | top |
| `SW_Tile_Shore_4m` | Shore tile 4 m | 384 | — | mesh | 4.0 × 4.0 × 1.82 | top |
| `SW_Tile_Cliff_4m` | Cliff edge tile 4 m | 8,752 | 2208 | mesh | 4.69 × 3.35 × 2.95 | top |
| `SW_Tile_Water_4m` | Water tile 4 m | 128 | — | none | 4.0 × 4.0 × 0.06 | top |
