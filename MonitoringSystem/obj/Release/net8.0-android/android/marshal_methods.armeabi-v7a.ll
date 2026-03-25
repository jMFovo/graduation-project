; ModuleID = 'marshal_methods.armeabi-v7a.ll'
source_filename = "marshal_methods.armeabi-v7a.ll"
target datalayout = "e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64"
target triple = "armv7-unknown-linux-android21"

%struct.MarshalMethodName = type {
	i64, ; uint64_t id
	ptr ; char* name
}

%struct.MarshalMethodsManagedClass = type {
	i32, ; uint32_t token
	ptr ; MonoClass klass
}

@assembly_image_cache = dso_local local_unnamed_addr global [159 x ptr] zeroinitializer, align 4

; Each entry maps hash of an assembly name to an index into the `assembly_image_cache` array
@assembly_image_cache_hashes = dso_local local_unnamed_addr constant [318 x i32] [
	i32 2616222, ; 0: System.Net.NetworkInformation.dll => 0x27eb9e => 123
	i32 10166715, ; 1: System.Net.NameResolution.dll => 0x9b21bb => 122
	i32 10266594, ; 2: LiveChartsCore.SkiaSharpView.dll => 0x9ca7e2 => 39
	i32 39109920, ; 3: Newtonsoft.Json.dll => 0x254c520 => 54
	i32 42639949, ; 4: System.Threading.Thread => 0x28aa24d => 148
	i32 67008169, ; 5: zh-Hant\Microsoft.Maui.Controls.resources => 0x3fe76a9 => 33
	i32 72070932, ; 6: Microsoft.Maui.Graphics.dll => 0x44bb714 => 53
	i32 117431740, ; 7: System.Runtime.InteropServices => 0x6ffddbc => 137
	i32 142721839, ; 8: System.Net.WebHeaderCollection => 0x881c32f => 130
	i32 165246403, ; 9: Xamarin.AndroidX.Collection.dll => 0x9d975c3 => 70
	i32 182336117, ; 10: Xamarin.AndroidX.SwipeRefreshLayout.dll => 0xade3a75 => 88
	i32 195452805, ; 11: vi/Microsoft.Maui.Controls.resources.dll => 0xba65f85 => 30
	i32 199333315, ; 12: zh-HK/Microsoft.Maui.Controls.resources.dll => 0xbe195c3 => 31
	i32 205061960, ; 13: System.ComponentModel => 0xc38ff48 => 104
	i32 230752869, ; 14: Microsoft.CSharp.dll => 0xdc10265 => 96
	i32 280992041, ; 15: cs/Microsoft.Maui.Controls.resources.dll => 0x10bf9929 => 2
	i32 298918909, ; 16: System.Net.Ping.dll => 0x11d123fd => 124
	i32 317674968, ; 17: vi\Microsoft.Maui.Controls.resources => 0x12ef55d8 => 30
	i32 318968648, ; 18: Xamarin.AndroidX.Activity.dll => 0x13031348 => 66
	i32 336156722, ; 19: ja/Microsoft.Maui.Controls.resources.dll => 0x14095832 => 15
	i32 342366114, ; 20: Xamarin.AndroidX.Lifecycle.Common => 0x146817a2 => 77
	i32 347068432, ; 21: SQLitePCLRaw.lib.e_sqlite3.android.dll => 0x14afd810 => 63
	i32 356389973, ; 22: it/Microsoft.Maui.Controls.resources.dll => 0x153e1455 => 14
	i32 367780167, ; 23: System.IO.Pipes => 0x15ebe147 => 115
	i32 375677976, ; 24: System.Net.ServicePoint.dll => 0x16646418 => 128
	i32 379916513, ; 25: System.Threading.Thread.dll => 0x16a510e1 => 148
	i32 385762202, ; 26: System.Memory.dll => 0x16fe439a => 118
	i32 395744057, ; 27: _Microsoft.Android.Resource.Designer => 0x17969339 => 34
	i32 435591531, ; 28: sv/Microsoft.Maui.Controls.resources.dll => 0x19f6996b => 26
	i32 442565967, ; 29: System.Collections => 0x1a61054f => 100
	i32 450948140, ; 30: Xamarin.AndroidX.Fragment.dll => 0x1ae0ec2c => 76
	i32 456227837, ; 31: System.Web.HttpUtility.dll => 0x1b317bfd => 150
	i32 459347974, ; 32: System.Runtime.Serialization.Primitives.dll => 0x1b611806 => 141
	i32 469710990, ; 33: System.dll => 0x1bff388e => 153
	i32 498788369, ; 34: System.ObjectModel => 0x1dbae811 => 132
	i32 500358224, ; 35: id/Microsoft.Maui.Controls.resources.dll => 0x1dd2dc50 => 13
	i32 503918385, ; 36: fi/Microsoft.Maui.Controls.resources.dll => 0x1e092f31 => 7
	i32 513247710, ; 37: Microsoft.Extensions.Primitives.dll => 0x1e9789de => 48
	i32 525008092, ; 38: SkiaSharp.dll => 0x1f4afcdc => 55
	i32 539058512, ; 39: Microsoft.Extensions.Logging => 0x20216150 => 45
	i32 592146354, ; 40: pt-BR/Microsoft.Maui.Controls.resources.dll => 0x234b6fb2 => 21
	i32 627609679, ; 41: Xamarin.AndroidX.CustomView => 0x2568904f => 74
	i32 627931235, ; 42: nl\Microsoft.Maui.Controls.resources => 0x256d7863 => 19
	i32 662205335, ; 43: System.Text.Encodings.Web.dll => 0x27787397 => 145
	i32 663517072, ; 44: Xamarin.AndroidX.VersionedParcelable => 0x278c7790 => 89
	i32 672442732, ; 45: System.Collections.Concurrent => 0x2814a96c => 97
	i32 683518922, ; 46: System.Net.Security => 0x28bdabca => 127
	i32 688181140, ; 47: ca/Microsoft.Maui.Controls.resources.dll => 0x2904cf94 => 1
	i32 690569205, ; 48: System.Xml.Linq.dll => 0x29293ff5 => 151
	i32 706645707, ; 49: ko/Microsoft.Maui.Controls.resources.dll => 0x2a1e8ecb => 16
	i32 709557578, ; 50: de/Microsoft.Maui.Controls.resources.dll => 0x2a4afd4a => 4
	i32 722857257, ; 51: System.Runtime.Loader.dll => 0x2b15ed29 => 138
	i32 748832960, ; 52: SQLitePCLRaw.batteries_v2 => 0x2ca248c0 => 61
	i32 759454413, ; 53: System.Net.Requests => 0x2d445acd => 126
	i32 762598435, ; 54: System.IO.Pipes.dll => 0x2d745423 => 115
	i32 775507847, ; 55: System.IO.Compression => 0x2e394f87 => 114
	i32 777317022, ; 56: sk\Microsoft.Maui.Controls.resources => 0x2e54ea9e => 25
	i32 778756650, ; 57: SkiaSharp.HarfBuzz.dll => 0x2e6ae22a => 56
	i32 789151979, ; 58: Microsoft.Extensions.Options => 0x2f0980eb => 47
	i32 804715423, ; 59: System.Data.Common => 0x2ff6fb9f => 106
	i32 823281589, ; 60: System.Private.Uri.dll => 0x311247b5 => 133
	i32 830298997, ; 61: System.IO.Compression.Brotli => 0x317d5b75 => 113
	i32 904024072, ; 62: System.ComponentModel.Primitives.dll => 0x35e25008 => 102
	i32 926902833, ; 63: tr/Microsoft.Maui.Controls.resources.dll => 0x373f6a31 => 28
	i32 955402788, ; 64: Newtonsoft.Json => 0x38f24a24 => 54
	i32 967690846, ; 65: Xamarin.AndroidX.Lifecycle.Common.dll => 0x39adca5e => 77
	i32 991720014, ; 66: HslCommunication => 0x3b1c724e => 37
	i32 992768348, ; 67: System.Collections.dll => 0x3b2c715c => 100
	i32 1012816738, ; 68: Xamarin.AndroidX.SavedState.dll => 0x3c5e5b62 => 87
	i32 1019214401, ; 69: System.Drawing => 0x3cbffa41 => 111
	i32 1028951442, ; 70: Microsoft.Extensions.DependencyInjection.Abstractions => 0x3d548d92 => 44
	i32 1029334545, ; 71: da/Microsoft.Maui.Controls.resources.dll => 0x3d5a6611 => 3
	i32 1034083993, ; 72: LiveChartsCore.SkiaSharpView.Maui.dll => 0x3da2de99 => 40
	i32 1035644815, ; 73: Xamarin.AndroidX.AppCompat => 0x3dbaaf8f => 67
	i32 1036536393, ; 74: System.Drawing.Primitives.dll => 0x3dc84a49 => 110
	i32 1044663988, ; 75: System.Linq.Expressions.dll => 0x3e444eb4 => 116
	i32 1052210849, ; 76: Xamarin.AndroidX.Lifecycle.ViewModel.dll => 0x3eb776a1 => 79
	i32 1082857460, ; 77: System.ComponentModel.TypeConverter => 0x408b17f4 => 103
	i32 1084122840, ; 78: Xamarin.Kotlin.StdLib => 0x409e66d8 => 93
	i32 1098259244, ; 79: System => 0x41761b2c => 153
	i32 1118262833, ; 80: ko\Microsoft.Maui.Controls.resources => 0x42a75631 => 16
	i32 1168523401, ; 81: pt\Microsoft.Maui.Controls.resources => 0x45a64089 => 22
	i32 1178241025, ; 82: Xamarin.AndroidX.Navigation.Runtime.dll => 0x463a8801 => 84
	i32 1203215381, ; 83: pl/Microsoft.Maui.Controls.resources.dll => 0x47b79c15 => 20
	i32 1208641965, ; 84: System.Diagnostics.Process => 0x480a69ad => 108
	i32 1214827643, ; 85: CommunityToolkit.Mvvm => 0x4868cc7b => 35
	i32 1234928153, ; 86: nb/Microsoft.Maui.Controls.resources.dll => 0x499b8219 => 18
	i32 1260983243, ; 87: cs\Microsoft.Maui.Controls.resources => 0x4b2913cb => 2
	i32 1283425954, ; 88: LiveChartsCore.SkiaSharpView => 0x4c7f86a2 => 39
	i32 1292207520, ; 89: SQLitePCLRaw.core.dll => 0x4d0585a0 => 62
	i32 1293217323, ; 90: Xamarin.AndroidX.DrawerLayout.dll => 0x4d14ee2b => 75
	i32 1324164729, ; 91: System.Linq => 0x4eed2679 => 117
	i32 1357010908, ; 92: System.IO.Ports.dll => 0x50e257dc => 65
	i32 1373134921, ; 93: zh-Hans\Microsoft.Maui.Controls.resources => 0x51d86049 => 32
	i32 1376866003, ; 94: Xamarin.AndroidX.SavedState => 0x52114ed3 => 87
	i32 1406073936, ; 95: Xamarin.AndroidX.CoordinatorLayout => 0x53cefc50 => 71
	i32 1408764838, ; 96: System.Runtime.Serialization.Formatters.dll => 0x53f80ba6 => 140
	i32 1430672901, ; 97: ar\Microsoft.Maui.Controls.resources => 0x55465605 => 0
	i32 1452070440, ; 98: System.Formats.Asn1.dll => 0x568cd628 => 112
	i32 1458022317, ; 99: System.Net.Security.dll => 0x56e7a7ad => 127
	i32 1461004990, ; 100: es\Microsoft.Maui.Controls.resources => 0x57152abe => 6
	i32 1462112819, ; 101: System.IO.Compression.dll => 0x57261233 => 114
	i32 1469204771, ; 102: Xamarin.AndroidX.AppCompat.AppCompatResources => 0x57924923 => 68
	i32 1470490898, ; 103: Microsoft.Extensions.Primitives => 0x57a5e912 => 48
	i32 1480492111, ; 104: System.IO.Compression.Brotli.dll => 0x583e844f => 113
	i32 1493001747, ; 105: hi/Microsoft.Maui.Controls.resources.dll => 0x58fd6613 => 10
	i32 1514721132, ; 106: el/Microsoft.Maui.Controls.resources.dll => 0x5a48cf6c => 5
	i32 1543031311, ; 107: System.Text.RegularExpressions.dll => 0x5bf8ca0f => 147
	i32 1551623176, ; 108: sk/Microsoft.Maui.Controls.resources.dll => 0x5c7be408 => 25
	i32 1622152042, ; 109: Xamarin.AndroidX.Loader.dll => 0x60b0136a => 81
	i32 1623212457, ; 110: SkiaSharp.Views.Maui.Controls => 0x60c041a9 => 58
	i32 1624863272, ; 111: Xamarin.AndroidX.ViewPager2 => 0x60d97228 => 91
	i32 1636350590, ; 112: Xamarin.AndroidX.CursorAdapter => 0x6188ba7e => 73
	i32 1639515021, ; 113: System.Net.Http.dll => 0x61b9038d => 119
	i32 1639986890, ; 114: System.Text.RegularExpressions => 0x61c036ca => 147
	i32 1641389582, ; 115: System.ComponentModel.EventBasedAsync.dll => 0x61d59e0e => 101
	i32 1657153582, ; 116: System.Runtime => 0x62c6282e => 142
	i32 1658251792, ; 117: Xamarin.Google.Android.Material.dll => 0x62d6ea10 => 92
	i32 1677501392, ; 118: System.Net.Primitives.dll => 0x63fca3d0 => 125
	i32 1679769178, ; 119: System.Security.Cryptography => 0x641f3e5a => 144
	i32 1711441057, ; 120: SQLitePCLRaw.lib.e_sqlite3.android => 0x660284a1 => 63
	i32 1729485958, ; 121: Xamarin.AndroidX.CardView.dll => 0x6715dc86 => 69
	i32 1736233607, ; 122: ro/Microsoft.Maui.Controls.resources.dll => 0x677cd287 => 23
	i32 1743415430, ; 123: ca\Microsoft.Maui.Controls.resources => 0x67ea6886 => 1
	i32 1763938596, ; 124: System.Diagnostics.TraceSource.dll => 0x69239124 => 109
	i32 1766324549, ; 125: Xamarin.AndroidX.SwipeRefreshLayout => 0x6947f945 => 88
	i32 1770582343, ; 126: Microsoft.Extensions.Logging.dll => 0x6988f147 => 45
	i32 1780572499, ; 127: Mono.Android.Runtime.dll => 0x6a216153 => 157
	i32 1782862114, ; 128: ms\Microsoft.Maui.Controls.resources => 0x6a445122 => 17
	i32 1788241197, ; 129: Xamarin.AndroidX.Fragment => 0x6a96652d => 76
	i32 1793755602, ; 130: he\Microsoft.Maui.Controls.resources => 0x6aea89d2 => 9
	i32 1808609942, ; 131: Xamarin.AndroidX.Loader => 0x6bcd3296 => 81
	i32 1813058853, ; 132: Xamarin.Kotlin.StdLib.dll => 0x6c111525 => 93
	i32 1813201214, ; 133: Xamarin.Google.Android.Material => 0x6c13413e => 92
	i32 1818569960, ; 134: Xamarin.AndroidX.Navigation.UI.dll => 0x6c652ce8 => 85
	i32 1824722060, ; 135: System.Runtime.Serialization.Formatters => 0x6cc30c8c => 140
	i32 1828688058, ; 136: Microsoft.Extensions.Logging.Abstractions.dll => 0x6cff90ba => 46
	i32 1842015223, ; 137: uk/Microsoft.Maui.Controls.resources.dll => 0x6dcaebf7 => 29
	i32 1853025655, ; 138: sv\Microsoft.Maui.Controls.resources => 0x6e72ed77 => 26
	i32 1858542181, ; 139: System.Linq.Expressions => 0x6ec71a65 => 116
	i32 1875935024, ; 140: fr\Microsoft.Maui.Controls.resources => 0x6fd07f30 => 8
	i32 1910275211, ; 141: System.Collections.NonGeneric.dll => 0x71dc7c8b => 98
	i32 1939592360, ; 142: System.Private.Xml.Linq => 0x739bd4a8 => 134
	i32 1968388702, ; 143: Microsoft.Extensions.Configuration.dll => 0x75533a5e => 41
	i32 2003115576, ; 144: el\Microsoft.Maui.Controls.resources => 0x77651e38 => 5
	i32 2019465201, ; 145: Xamarin.AndroidX.Lifecycle.ViewModel => 0x785e97f1 => 79
	i32 2025202353, ; 146: ar/Microsoft.Maui.Controls.resources.dll => 0x78b622b1 => 0
	i32 2045470958, ; 147: System.Private.Xml => 0x79eb68ee => 135
	i32 2055257422, ; 148: Xamarin.AndroidX.Lifecycle.LiveData.Core.dll => 0x7a80bd4e => 78
	i32 2066184531, ; 149: de\Microsoft.Maui.Controls.resources => 0x7b277953 => 4
	i32 2070888862, ; 150: System.Diagnostics.TraceSource => 0x7b6f419e => 109
	i32 2079903147, ; 151: System.Runtime.dll => 0x7bf8cdab => 142
	i32 2090596640, ; 152: System.Numerics.Vectors => 0x7c9bf920 => 131
	i32 2103459038, ; 153: SQLitePCLRaw.provider.e_sqlite3.dll => 0x7d603cde => 64
	i32 2127167465, ; 154: System.Console => 0x7ec9ffe9 => 105
	i32 2142473426, ; 155: System.Collections.Specialized => 0x7fb38cd2 => 99
	i32 2159891885, ; 156: Microsoft.Maui => 0x80bd55ad => 51
	i32 2169148018, ; 157: hu\Microsoft.Maui.Controls.resources => 0x814a9272 => 12
	i32 2181898931, ; 158: Microsoft.Extensions.Options.dll => 0x820d22b3 => 47
	i32 2192057212, ; 159: Microsoft.Extensions.Logging.Abstractions => 0x82a8237c => 46
	i32 2193016926, ; 160: System.ObjectModel.dll => 0x82b6c85e => 132
	i32 2201107256, ; 161: Xamarin.KotlinX.Coroutines.Core.Jvm.dll => 0x83323b38 => 94
	i32 2201231467, ; 162: System.Net.Http => 0x8334206b => 119
	i32 2207618523, ; 163: it\Microsoft.Maui.Controls.resources => 0x839595db => 14
	i32 2266799131, ; 164: Microsoft.Extensions.Configuration.Abstractions => 0x871c9c1b => 42
	i32 2270573516, ; 165: fr/Microsoft.Maui.Controls.resources.dll => 0x875633cc => 8
	i32 2279755925, ; 166: Xamarin.AndroidX.RecyclerView.dll => 0x87e25095 => 86
	i32 2295906218, ; 167: System.Net.Sockets => 0x88d8bfaa => 129
	i32 2298471582, ; 168: System.Net.Mail => 0x88ffe49e => 121
	i32 2303942373, ; 169: nb\Microsoft.Maui.Controls.resources => 0x89535ee5 => 18
	i32 2305521784, ; 170: System.Private.CoreLib.dll => 0x896b7878 => 155
	i32 2340441535, ; 171: System.Runtime.InteropServices.RuntimeInformation.dll => 0x8b804dbf => 136
	i32 2353062107, ; 172: System.Net.Primitives => 0x8c40e0db => 125
	i32 2364201794, ; 173: SkiaSharp.Views.Maui.Core => 0x8ceadb42 => 59
	i32 2368005991, ; 174: System.Xml.ReaderWriter.dll => 0x8d24e767 => 152
	i32 2371007202, ; 175: Microsoft.Extensions.Configuration => 0x8d52b2e2 => 41
	i32 2395872292, ; 176: id\Microsoft.Maui.Controls.resources => 0x8ece1c24 => 13
	i32 2401565422, ; 177: System.Web.HttpUtility => 0x8f24faee => 150
	i32 2427813419, ; 178: hi\Microsoft.Maui.Controls.resources => 0x90b57e2b => 10
	i32 2435356389, ; 179: System.Console.dll => 0x912896e5 => 105
	i32 2458678730, ; 180: System.Net.Sockets.dll => 0x928c75ca => 129
	i32 2465273461, ; 181: SQLitePCLRaw.batteries_v2.dll => 0x92f11675 => 61
	i32 2471841756, ; 182: netstandard.dll => 0x93554fdc => 154
	i32 2475788418, ; 183: Java.Interop.dll => 0x93918882 => 156
	i32 2480646305, ; 184: Microsoft.Maui.Controls => 0x93dba8a1 => 49
	i32 2483903535, ; 185: System.ComponentModel.EventBasedAsync => 0x940d5c2f => 101
	i32 2484371297, ; 186: System.Net.ServicePoint => 0x94147f61 => 128
	i32 2550873716, ; 187: hr\Microsoft.Maui.Controls.resources => 0x980b3e74 => 11
	i32 2556439392, ; 188: LiveChartsCore.SkiaSharpView.Maui => 0x98602b60 => 40
	i32 2562349572, ; 189: Microsoft.CSharp => 0x98ba5a04 => 96
	i32 2570120770, ; 190: System.Text.Encodings.Web => 0x9930ee42 => 145
	i32 2585805581, ; 191: System.Net.Ping => 0x9a20430d => 124
	i32 2593496499, ; 192: pl\Microsoft.Maui.Controls.resources => 0x9a959db3 => 20
	i32 2605712449, ; 193: Xamarin.KotlinX.Coroutines.Core.Jvm => 0x9b500441 => 94
	i32 2617129537, ; 194: System.Private.Xml.dll => 0x9bfe3a41 => 135
	i32 2620871830, ; 195: Xamarin.AndroidX.CursorAdapter.dll => 0x9c375496 => 73
	i32 2625339995, ; 196: SkiaSharp.Views.Maui.Core.dll => 0x9c7b825b => 59
	i32 2626831493, ; 197: ja\Microsoft.Maui.Controls.resources => 0x9c924485 => 15
	i32 2663698177, ; 198: System.Runtime.Loader => 0x9ec4cf01 => 138
	i32 2665622720, ; 199: System.Drawing.Primitives => 0x9ee22cc0 => 110
	i32 2676780864, ; 200: System.Data.Common.dll => 0x9f8c6f40 => 106
	i32 2717744543, ; 201: System.Security.Claims => 0xa1fd7d9f => 143
	i32 2724373263, ; 202: System.Runtime.Numerics.dll => 0xa262a30f => 139
	i32 2732626843, ; 203: Xamarin.AndroidX.Activity => 0xa2e0939b => 66
	i32 2737747696, ; 204: Xamarin.AndroidX.AppCompat.AppCompatResources.dll => 0xa32eb6f0 => 68
	i32 2752995522, ; 205: pt-BR\Microsoft.Maui.Controls.resources => 0xa41760c2 => 21
	i32 2758225723, ; 206: Microsoft.Maui.Controls.Xaml => 0xa4672f3b => 50
	i32 2764765095, ; 207: Microsoft.Maui.dll => 0xa4caf7a7 => 51
	i32 2778768386, ; 208: Xamarin.AndroidX.ViewPager.dll => 0xa5a0a402 => 90
	i32 2785988530, ; 209: th\Microsoft.Maui.Controls.resources => 0xa60ecfb2 => 27
	i32 2795602088, ; 210: SkiaSharp.Views.Android.dll => 0xa6a180a8 => 57
	i32 2801831435, ; 211: Microsoft.Maui.Graphics => 0xa7008e0b => 53
	i32 2806116107, ; 212: es/Microsoft.Maui.Controls.resources.dll => 0xa741ef0b => 6
	i32 2810250172, ; 213: Xamarin.AndroidX.CoordinatorLayout.dll => 0xa78103bc => 71
	i32 2831556043, ; 214: nl/Microsoft.Maui.Controls.resources.dll => 0xa8c61dcb => 19
	i32 2853208004, ; 215: Xamarin.AndroidX.ViewPager => 0xaa107fc4 => 90
	i32 2861189240, ; 216: Microsoft.Maui.Essentials => 0xaa8a4878 => 52
	i32 2909740682, ; 217: System.Private.CoreLib => 0xad6f1e8a => 155
	i32 2912489636, ; 218: SkiaSharp.Views.Android => 0xad9910a4 => 57
	i32 2916838712, ; 219: Xamarin.AndroidX.ViewPager2.dll => 0xaddb6d38 => 91
	i32 2919462931, ; 220: System.Numerics.Vectors.dll => 0xae037813 => 131
	i32 2959614098, ; 221: System.ComponentModel.dll => 0xb0682092 => 104
	i32 2978675010, ; 222: Xamarin.AndroidX.DrawerLayout => 0xb18af942 => 75
	i32 3038032645, ; 223: _Microsoft.Android.Resource.Designer.dll => 0xb514b305 => 34
	i32 3057625584, ; 224: Xamarin.AndroidX.Navigation.Common => 0xb63fa9f0 => 82
	i32 3059408633, ; 225: Mono.Android.Runtime => 0xb65adef9 => 157
	i32 3059793426, ; 226: System.ComponentModel.Primitives => 0xb660be12 => 102
	i32 3077302341, ; 227: hu/Microsoft.Maui.Controls.resources.dll => 0xb76be845 => 12
	i32 3081706019, ; 228: LiveChartsCore => 0xb7af1a23 => 38
	i32 3099732863, ; 229: System.Security.Claims.dll => 0xb8c22b7f => 143
	i32 3103600923, ; 230: System.Formats.Asn1 => 0xb8fd311b => 112
	i32 3178803400, ; 231: Xamarin.AndroidX.Navigation.Fragment.dll => 0xbd78b0c8 => 83
	i32 3220365878, ; 232: System.Threading => 0xbff2e236 => 149
	i32 3258312781, ; 233: Xamarin.AndroidX.CardView => 0xc235e84d => 69
	i32 3286872994, ; 234: SQLite-net.dll => 0xc3e9b3a2 => 60
	i32 3305363605, ; 235: fi\Microsoft.Maui.Controls.resources => 0xc503d895 => 7
	i32 3306135358, ; 236: System.IO.Ports => 0xc50f9f3e => 65
	i32 3316684772, ; 237: System.Net.Requests.dll => 0xc5b097e4 => 126
	i32 3317135071, ; 238: Xamarin.AndroidX.CustomView.dll => 0xc5b776df => 74
	i32 3340387945, ; 239: SkiaSharp => 0xc71a4669 => 55
	i32 3346324047, ; 240: Xamarin.AndroidX.Navigation.Runtime => 0xc774da4f => 84
	i32 3357674450, ; 241: ru\Microsoft.Maui.Controls.resources => 0xc8220bd2 => 24
	i32 3358260929, ; 242: System.Text.Json => 0xc82afec1 => 146
	i32 3360279109, ; 243: SQLitePCLRaw.core => 0xc849ca45 => 62
	i32 3362522851, ; 244: Xamarin.AndroidX.Core => 0xc86c06e3 => 72
	i32 3366347497, ; 245: Java.Interop => 0xc8a662e9 => 156
	i32 3374999561, ; 246: Xamarin.AndroidX.RecyclerView => 0xc92a6809 => 86
	i32 3381016424, ; 247: da\Microsoft.Maui.Controls.resources => 0xc9863768 => 3
	i32 3384551493, ; 248: LiveChartsCore.dll => 0xc9bc2845 => 38
	i32 3428513518, ; 249: Microsoft.Extensions.DependencyInjection.dll => 0xcc5af6ee => 43
	i32 3430777524, ; 250: netstandard => 0xcc7d82b4 => 154
	i32 3463511458, ; 251: hr/Microsoft.Maui.Controls.resources.dll => 0xce70fda2 => 11
	i32 3471940407, ; 252: System.ComponentModel.TypeConverter.dll => 0xcef19b37 => 103
	i32 3473156932, ; 253: SkiaSharp.Views.Maui.Controls.dll => 0xcf042b44 => 58
	i32 3476120550, ; 254: Mono.Android => 0xcf3163e6 => 158
	i32 3479583265, ; 255: ru/Microsoft.Maui.Controls.resources.dll => 0xcf663a21 => 24
	i32 3484440000, ; 256: ro\Microsoft.Maui.Controls.resources => 0xcfb055c0 => 23
	i32 3485117614, ; 257: System.Text.Json.dll => 0xcfbaacae => 146
	i32 3509114376, ; 258: System.Xml.Linq => 0xd128d608 => 151
	i32 3539954161, ; 259: System.Net.HttpListener => 0xd2ff69f1 => 120
	i32 3580758918, ; 260: zh-HK\Microsoft.Maui.Controls.resources => 0xd56e0b86 => 31
	i32 3583903301, ; 261: MonitoringSystem.dll => 0xd59e0645 => 95
	i32 3608519521, ; 262: System.Linq.dll => 0xd715a361 => 117
	i32 3624195450, ; 263: System.Runtime.InteropServices.RuntimeInformation => 0xd804d57a => 136
	i32 3641597786, ; 264: Xamarin.AndroidX.Lifecycle.LiveData.Core => 0xd90e5f5a => 78
	i32 3643446276, ; 265: tr\Microsoft.Maui.Controls.resources => 0xd92a9404 => 28
	i32 3643854240, ; 266: Xamarin.AndroidX.Navigation.Fragment => 0xd930cda0 => 83
	i32 3657292374, ; 267: Microsoft.Extensions.Configuration.Abstractions.dll => 0xd9fdda56 => 42
	i32 3660523487, ; 268: System.Net.NetworkInformation => 0xda2f27df => 123
	i32 3672681054, ; 269: Mono.Android.dll => 0xdae8aa5e => 158
	i32 3697841164, ; 270: zh-Hant/Microsoft.Maui.Controls.resources.dll => 0xdc68940c => 33
	i32 3724971120, ; 271: Xamarin.AndroidX.Navigation.Common.dll => 0xde068c70 => 82
	i32 3732100267, ; 272: System.Net.NameResolution => 0xde7354ab => 122
	i32 3748608112, ; 273: System.Diagnostics.DiagnosticSource => 0xdf6f3870 => 107
	i32 3754567612, ; 274: SQLitePCLRaw.provider.e_sqlite3 => 0xdfca27bc => 64
	i32 3786282454, ; 275: Xamarin.AndroidX.Collection => 0xe1ae15d6 => 70
	i32 3792276235, ; 276: System.Collections.NonGeneric => 0xe2098b0b => 98
	i32 3792835768, ; 277: HarfBuzzSharp => 0xe21214b8 => 36
	i32 3802395368, ; 278: System.Collections.Specialized.dll => 0xe2a3f2e8 => 99
	i32 3823082795, ; 279: System.Security.Cryptography.dll => 0xe3df9d2b => 144
	i32 3841636137, ; 280: Microsoft.Extensions.DependencyInjection.Abstractions.dll => 0xe4fab729 => 44
	i32 3844307129, ; 281: System.Net.Mail.dll => 0xe52378b9 => 121
	i32 3849253459, ; 282: System.Runtime.InteropServices.dll => 0xe56ef253 => 137
	i32 3870376305, ; 283: System.Net.HttpListener.dll => 0xe6b14171 => 120
	i32 3876362041, ; 284: SQLite-net => 0xe70c9739 => 60
	i32 3885497537, ; 285: System.Net.WebHeaderCollection.dll => 0xe797fcc1 => 130
	i32 3889960447, ; 286: zh-Hans/Microsoft.Maui.Controls.resources.dll => 0xe7dc15ff => 32
	i32 3896106733, ; 287: System.Collections.Concurrent.dll => 0xe839deed => 97
	i32 3896760992, ; 288: Xamarin.AndroidX.Core.dll => 0xe843daa0 => 72
	i32 3900485406, ; 289: HslCommunication.dll => 0xe87caf1e => 37
	i32 3921031405, ; 290: Xamarin.AndroidX.VersionedParcelable.dll => 0xe9b630ed => 89
	i32 3928044579, ; 291: System.Xml.ReaderWriter => 0xea213423 => 152
	i32 3931092270, ; 292: Xamarin.AndroidX.Navigation.UI => 0xea4fb52e => 85
	i32 3955647286, ; 293: Xamarin.AndroidX.AppCompat.dll => 0xebc66336 => 67
	i32 3980434154, ; 294: th/Microsoft.Maui.Controls.resources.dll => 0xed409aea => 27
	i32 3987592930, ; 295: he/Microsoft.Maui.Controls.resources.dll => 0xedadd6e2 => 9
	i32 4003436829, ; 296: System.Diagnostics.Process.dll => 0xee9f991d => 108
	i32 4003906742, ; 297: HarfBuzzSharp.dll => 0xeea6c4b6 => 36
	i32 4025784931, ; 298: System.Memory => 0xeff49a63 => 118
	i32 4046471985, ; 299: Microsoft.Maui.Controls.Xaml.dll => 0xf1304331 => 50
	i32 4066802364, ; 300: SkiaSharp.HarfBuzz => 0xf2667abc => 56
	i32 4068434129, ; 301: System.Private.Xml.Linq.dll => 0xf27f60d1 => 134
	i32 4073602200, ; 302: System.Threading.dll => 0xf2ce3c98 => 149
	i32 4078558486, ; 303: MonitoringSystem => 0xf319dd16 => 95
	i32 4094352644, ; 304: Microsoft.Maui.Essentials.dll => 0xf40add04 => 52
	i32 4099507663, ; 305: System.Drawing.dll => 0xf45985cf => 111
	i32 4100113165, ; 306: System.Private.Uri => 0xf462c30d => 133
	i32 4102112229, ; 307: pt/Microsoft.Maui.Controls.resources.dll => 0xf48143e5 => 22
	i32 4125707920, ; 308: ms/Microsoft.Maui.Controls.resources.dll => 0xf5e94e90 => 17
	i32 4126470640, ; 309: Microsoft.Extensions.DependencyInjection => 0xf5f4f1f0 => 43
	i32 4150914736, ; 310: uk\Microsoft.Maui.Controls.resources => 0xf769eeb0 => 29
	i32 4181436372, ; 311: System.Runtime.Serialization.Primitives => 0xf93ba7d4 => 141
	i32 4182413190, ; 312: Xamarin.AndroidX.Lifecycle.ViewModelSavedState.dll => 0xf94a8f86 => 80
	i32 4213026141, ; 313: System.Diagnostics.DiagnosticSource.dll => 0xfb1dad5d => 107
	i32 4271975918, ; 314: Microsoft.Maui.Controls.dll => 0xfea12dee => 49
	i32 4274623895, ; 315: CommunityToolkit.Mvvm.dll => 0xfec99597 => 35
	i32 4274976490, ; 316: System.Runtime.Numerics => 0xfecef6ea => 139
	i32 4292120959 ; 317: Xamarin.AndroidX.Lifecycle.ViewModelSavedState => 0xffd4917f => 80
], align 4

@assembly_image_cache_indices = dso_local local_unnamed_addr constant [318 x i32] [
	i32 123, ; 0
	i32 122, ; 1
	i32 39, ; 2
	i32 54, ; 3
	i32 148, ; 4
	i32 33, ; 5
	i32 53, ; 6
	i32 137, ; 7
	i32 130, ; 8
	i32 70, ; 9
	i32 88, ; 10
	i32 30, ; 11
	i32 31, ; 12
	i32 104, ; 13
	i32 96, ; 14
	i32 2, ; 15
	i32 124, ; 16
	i32 30, ; 17
	i32 66, ; 18
	i32 15, ; 19
	i32 77, ; 20
	i32 63, ; 21
	i32 14, ; 22
	i32 115, ; 23
	i32 128, ; 24
	i32 148, ; 25
	i32 118, ; 26
	i32 34, ; 27
	i32 26, ; 28
	i32 100, ; 29
	i32 76, ; 30
	i32 150, ; 31
	i32 141, ; 32
	i32 153, ; 33
	i32 132, ; 34
	i32 13, ; 35
	i32 7, ; 36
	i32 48, ; 37
	i32 55, ; 38
	i32 45, ; 39
	i32 21, ; 40
	i32 74, ; 41
	i32 19, ; 42
	i32 145, ; 43
	i32 89, ; 44
	i32 97, ; 45
	i32 127, ; 46
	i32 1, ; 47
	i32 151, ; 48
	i32 16, ; 49
	i32 4, ; 50
	i32 138, ; 51
	i32 61, ; 52
	i32 126, ; 53
	i32 115, ; 54
	i32 114, ; 55
	i32 25, ; 56
	i32 56, ; 57
	i32 47, ; 58
	i32 106, ; 59
	i32 133, ; 60
	i32 113, ; 61
	i32 102, ; 62
	i32 28, ; 63
	i32 54, ; 64
	i32 77, ; 65
	i32 37, ; 66
	i32 100, ; 67
	i32 87, ; 68
	i32 111, ; 69
	i32 44, ; 70
	i32 3, ; 71
	i32 40, ; 72
	i32 67, ; 73
	i32 110, ; 74
	i32 116, ; 75
	i32 79, ; 76
	i32 103, ; 77
	i32 93, ; 78
	i32 153, ; 79
	i32 16, ; 80
	i32 22, ; 81
	i32 84, ; 82
	i32 20, ; 83
	i32 108, ; 84
	i32 35, ; 85
	i32 18, ; 86
	i32 2, ; 87
	i32 39, ; 88
	i32 62, ; 89
	i32 75, ; 90
	i32 117, ; 91
	i32 65, ; 92
	i32 32, ; 93
	i32 87, ; 94
	i32 71, ; 95
	i32 140, ; 96
	i32 0, ; 97
	i32 112, ; 98
	i32 127, ; 99
	i32 6, ; 100
	i32 114, ; 101
	i32 68, ; 102
	i32 48, ; 103
	i32 113, ; 104
	i32 10, ; 105
	i32 5, ; 106
	i32 147, ; 107
	i32 25, ; 108
	i32 81, ; 109
	i32 58, ; 110
	i32 91, ; 111
	i32 73, ; 112
	i32 119, ; 113
	i32 147, ; 114
	i32 101, ; 115
	i32 142, ; 116
	i32 92, ; 117
	i32 125, ; 118
	i32 144, ; 119
	i32 63, ; 120
	i32 69, ; 121
	i32 23, ; 122
	i32 1, ; 123
	i32 109, ; 124
	i32 88, ; 125
	i32 45, ; 126
	i32 157, ; 127
	i32 17, ; 128
	i32 76, ; 129
	i32 9, ; 130
	i32 81, ; 131
	i32 93, ; 132
	i32 92, ; 133
	i32 85, ; 134
	i32 140, ; 135
	i32 46, ; 136
	i32 29, ; 137
	i32 26, ; 138
	i32 116, ; 139
	i32 8, ; 140
	i32 98, ; 141
	i32 134, ; 142
	i32 41, ; 143
	i32 5, ; 144
	i32 79, ; 145
	i32 0, ; 146
	i32 135, ; 147
	i32 78, ; 148
	i32 4, ; 149
	i32 109, ; 150
	i32 142, ; 151
	i32 131, ; 152
	i32 64, ; 153
	i32 105, ; 154
	i32 99, ; 155
	i32 51, ; 156
	i32 12, ; 157
	i32 47, ; 158
	i32 46, ; 159
	i32 132, ; 160
	i32 94, ; 161
	i32 119, ; 162
	i32 14, ; 163
	i32 42, ; 164
	i32 8, ; 165
	i32 86, ; 166
	i32 129, ; 167
	i32 121, ; 168
	i32 18, ; 169
	i32 155, ; 170
	i32 136, ; 171
	i32 125, ; 172
	i32 59, ; 173
	i32 152, ; 174
	i32 41, ; 175
	i32 13, ; 176
	i32 150, ; 177
	i32 10, ; 178
	i32 105, ; 179
	i32 129, ; 180
	i32 61, ; 181
	i32 154, ; 182
	i32 156, ; 183
	i32 49, ; 184
	i32 101, ; 185
	i32 128, ; 186
	i32 11, ; 187
	i32 40, ; 188
	i32 96, ; 189
	i32 145, ; 190
	i32 124, ; 191
	i32 20, ; 192
	i32 94, ; 193
	i32 135, ; 194
	i32 73, ; 195
	i32 59, ; 196
	i32 15, ; 197
	i32 138, ; 198
	i32 110, ; 199
	i32 106, ; 200
	i32 143, ; 201
	i32 139, ; 202
	i32 66, ; 203
	i32 68, ; 204
	i32 21, ; 205
	i32 50, ; 206
	i32 51, ; 207
	i32 90, ; 208
	i32 27, ; 209
	i32 57, ; 210
	i32 53, ; 211
	i32 6, ; 212
	i32 71, ; 213
	i32 19, ; 214
	i32 90, ; 215
	i32 52, ; 216
	i32 155, ; 217
	i32 57, ; 218
	i32 91, ; 219
	i32 131, ; 220
	i32 104, ; 221
	i32 75, ; 222
	i32 34, ; 223
	i32 82, ; 224
	i32 157, ; 225
	i32 102, ; 226
	i32 12, ; 227
	i32 38, ; 228
	i32 143, ; 229
	i32 112, ; 230
	i32 83, ; 231
	i32 149, ; 232
	i32 69, ; 233
	i32 60, ; 234
	i32 7, ; 235
	i32 65, ; 236
	i32 126, ; 237
	i32 74, ; 238
	i32 55, ; 239
	i32 84, ; 240
	i32 24, ; 241
	i32 146, ; 242
	i32 62, ; 243
	i32 72, ; 244
	i32 156, ; 245
	i32 86, ; 246
	i32 3, ; 247
	i32 38, ; 248
	i32 43, ; 249
	i32 154, ; 250
	i32 11, ; 251
	i32 103, ; 252
	i32 58, ; 253
	i32 158, ; 254
	i32 24, ; 255
	i32 23, ; 256
	i32 146, ; 257
	i32 151, ; 258
	i32 120, ; 259
	i32 31, ; 260
	i32 95, ; 261
	i32 117, ; 262
	i32 136, ; 263
	i32 78, ; 264
	i32 28, ; 265
	i32 83, ; 266
	i32 42, ; 267
	i32 123, ; 268
	i32 158, ; 269
	i32 33, ; 270
	i32 82, ; 271
	i32 122, ; 272
	i32 107, ; 273
	i32 64, ; 274
	i32 70, ; 275
	i32 98, ; 276
	i32 36, ; 277
	i32 99, ; 278
	i32 144, ; 279
	i32 44, ; 280
	i32 121, ; 281
	i32 137, ; 282
	i32 120, ; 283
	i32 60, ; 284
	i32 130, ; 285
	i32 32, ; 286
	i32 97, ; 287
	i32 72, ; 288
	i32 37, ; 289
	i32 89, ; 290
	i32 152, ; 291
	i32 85, ; 292
	i32 67, ; 293
	i32 27, ; 294
	i32 9, ; 295
	i32 108, ; 296
	i32 36, ; 297
	i32 118, ; 298
	i32 50, ; 299
	i32 56, ; 300
	i32 134, ; 301
	i32 149, ; 302
	i32 95, ; 303
	i32 52, ; 304
	i32 111, ; 305
	i32 133, ; 306
	i32 22, ; 307
	i32 17, ; 308
	i32 43, ; 309
	i32 29, ; 310
	i32 141, ; 311
	i32 80, ; 312
	i32 107, ; 313
	i32 49, ; 314
	i32 35, ; 315
	i32 139, ; 316
	i32 80 ; 317
], align 4

@marshal_methods_number_of_classes = dso_local local_unnamed_addr constant i32 0, align 4

@marshal_methods_class_cache = dso_local local_unnamed_addr global [0 x %struct.MarshalMethodsManagedClass] zeroinitializer, align 4

; Names of classes in which marshal methods reside
@mm_class_names = dso_local local_unnamed_addr constant [0 x ptr] zeroinitializer, align 4

@mm_method_names = dso_local local_unnamed_addr constant [1 x %struct.MarshalMethodName] [
	%struct.MarshalMethodName {
		i64 0, ; id 0x0; name: 
		ptr @.MarshalMethodName.0_name; char* name
	} ; 0
], align 8

; get_function_pointer (uint32_t mono_image_index, uint32_t class_index, uint32_t method_token, void*& target_ptr)
@get_function_pointer = internal dso_local unnamed_addr global ptr null, align 4

; Functions

; Function attributes: "min-legal-vector-width"="0" mustprogress nofree norecurse nosync "no-trapping-math"="true" nounwind "stack-protector-buffer-size"="8" uwtable willreturn
define void @xamarin_app_init(ptr nocapture noundef readnone %env, ptr noundef %fn) local_unnamed_addr #0
{
	%fnIsNull = icmp eq ptr %fn, null
	br i1 %fnIsNull, label %1, label %2

1: ; preds = %0
	%putsResult = call noundef i32 @puts(ptr @.str.0)
	call void @abort()
	unreachable 

2: ; preds = %1, %0
	store ptr %fn, ptr @get_function_pointer, align 4, !tbaa !3
	ret void
}

; Strings
@.str.0 = private unnamed_addr constant [40 x i8] c"get_function_pointer MUST be specified\0A\00", align 1

;MarshalMethodName
@.MarshalMethodName.0_name = private unnamed_addr constant [1 x i8] c"\00", align 1

; External functions

; Function attributes: noreturn "no-trapping-math"="true" nounwind "stack-protector-buffer-size"="8"
declare void @abort() local_unnamed_addr #2

; Function attributes: nofree nounwind
declare noundef i32 @puts(ptr noundef) local_unnamed_addr #1
attributes #0 = { "min-legal-vector-width"="0" mustprogress nofree norecurse nosync "no-trapping-math"="true" nounwind "stack-protector-buffer-size"="8" "target-cpu"="generic" "target-features"="+armv7-a,+d32,+dsp,+fp64,+neon,+vfp2,+vfp2sp,+vfp3,+vfp3d16,+vfp3d16sp,+vfp3sp,-aes,-fp-armv8,-fp-armv8d16,-fp-armv8d16sp,-fp-armv8sp,-fp16,-fp16fml,-fullfp16,-sha2,-thumb-mode,-vfp4,-vfp4d16,-vfp4d16sp,-vfp4sp" uwtable willreturn }
attributes #1 = { nofree nounwind }
attributes #2 = { noreturn "no-trapping-math"="true" nounwind "stack-protector-buffer-size"="8" "target-cpu"="generic" "target-features"="+armv7-a,+d32,+dsp,+fp64,+neon,+vfp2,+vfp2sp,+vfp3,+vfp3d16,+vfp3d16sp,+vfp3sp,-aes,-fp-armv8,-fp-armv8d16,-fp-armv8d16sp,-fp-armv8sp,-fp16,-fp16fml,-fullfp16,-sha2,-thumb-mode,-vfp4,-vfp4d16,-vfp4d16sp,-vfp4sp" }

; Metadata
!llvm.module.flags = !{!0, !1, !7}
!0 = !{i32 1, !"wchar_size", i32 4}
!1 = !{i32 7, !"PIC Level", i32 2}
!llvm.ident = !{!2}
!2 = !{!"Xamarin.Android remotes/origin/release/8.0.4xx @ a8cd27e430e55df3e3c1e3a43d35c11d9512a2db"}
!3 = !{!4, !4, i64 0}
!4 = !{!"any pointer", !5, i64 0}
!5 = !{!"omnipotent char", !6, i64 0}
!6 = !{!"Simple C++ TBAA"}
!7 = !{i32 1, !"min_enum_size", i32 4}
