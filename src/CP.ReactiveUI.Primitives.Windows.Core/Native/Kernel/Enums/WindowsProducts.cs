// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

/// <summary>Windows Product types, returned by GetProductInfo.</summary>
public enum WindowsProducts
{
    /// <summary>The Unlicensed value.</summary>
    [Description("Unlicensed")]
    PRODUCT_UNLICENSED = unchecked((int)0xABCDABCD),
    /// <summary>PRODUCT UNDEFINED.</summary>
    PRODUCT_UNDEFINED = 0,

    /// <summary>The Ultimate value.</summary>
    [Description("Ultimate")]
    PRODUCT_ULTIMATE = 1,

    /// <summary>Home Basic.</summary>
    [Description("Home Basic")]
    PRODUCT_HOME_BASIC = 2,

    /// <summary>Home Premium.</summary>
    [Description("Home Premium")]
    PRODUCT_HOME_PREMIUM = 3,

    /// <summary>The Enterprise value.</summary>
    [Description("Enterprise")]
    PRODUCT_ENTERPRISE = 4,

    /// <summary>Home Basic N.</summary>
    [Description("Home Basic N")]
    PRODUCT_HOME_BASIC_N = 5,

    /// <summary>The Business value.</summary>
    [Description("Business")]
    PRODUCT_BUSINESS = 6,

    /// <summary>Server Standard.</summary>
    [Description("Server Standard")]
    PRODUCT_STANDARD_SERVER = 7,

    /// <summary>Datacenter Server.</summary>
    [Description("Datacenter Server")]
    PRODUCT_DATACENTER_SERVER = 8,

    /// <summary>Smallbusines Server.</summary>
    [Description("Smallbusines Server")]
    PRODUCT_SMALLBUSINESS_SERVER = 9,

    /// <summary>Server Enterprise (full installation).</summary>
    [Description("Server Enterprise (full installation)")]
    PRODUCT_ENTERPRISE_SERVER = 10,

    /// <summary>The Starter value.</summary>
    [Description("Starter")]
    PRODUCT_STARTER = 11,

    /// <summary>Server Datacenter (core installation).</summary>
    [Description("Server Datacenter (core installation)")]
    PRODUCT_DATACENTER_SERVER_CORE = 12,

    /// <summary>Server Standard (core installation).</summary>
    [Description("Server Standard (core installation)")]
    PRODUCT_STANDARD_SERVER_CORE = 13,

    /// <summary>Server Enterprise (core installation).</summary>
    [Description("Server Enterprise (core installation)")]
    PRODUCT_ENTERPRISE_SERVER_CORE = 14,

    /// <summary>Server Enterprise for Itanium-based Systems.</summary>
    [Description("Server Enterprise for Itanium-based Systems")]
    PRODUCT_ENTERPRISE_SERVER_IA64 = 15,

    /// <summary>Business N.</summary>
    [Description("Business N")]
    PRODUCT_BUSINESS_N = 16,

    /// <summary>Web Server (full installation).</summary>
    [Description("Web Server (full installation)")]
    PRODUCT_WEB_SERVER = 17,

    /// <summary>HPC Edition.</summary>
    [Description("HPC Edition")]
    PRODUCT_CLUSTER_SERVER = 18,

    /// <summary>Windows Storage Server.</summary>
    [Description("Windows Storage Server")]
    PRODUCT_HOME_SERVER = 19,

    /// <summary>Storage Server Express.</summary>
    [Description("Storage Server Express")]
    PRODUCT_STORAGE_EXPRESS_SERVER = 20,

    /// <summary>Storage Server Standard.</summary>
    [Description("Storage Server Standard")]
    PRODUCT_STORAGE_STANDARD_SERVER = 21,

    /// <summary>Storage Server Workgroup.</summary>
    [Description("Storage Server Workgroup")]
    PRODUCT_STORAGE_WORKGROUP_SERVER = 22,

    /// <summary>Enterprise Storage Server.</summary>
    [Description("Enterprise Storage Server")]
    PRODUCT_STORAGE_ENTERPRISE_SERVER = 23,

    /// <summary>Windows Server for Windows Essential Server Solutions.</summary>
    [Description("Windows Server for Windows Essential Server Solutions")]
    PRODUCT_SERVER_FOR_SMALLBUSINESS = 24,

    /// <summary>Small Business Server Premium.</summary>
    [Description("Small Business Server Premium")]
    PRODUCT_SMALLBUSINESS_SERVER_PREMIUM = 25,

    /// <summary>Home Premium N.</summary>
    [Description("Home Premium N")]
    PRODUCT_HOME_PREMIUM_N = 26,

    /// <summary>Enterprise N.</summary>
    [Description("Enterprise N")]
    PRODUCT_ENTERPRISE_N = 27,

    /// <summary>Ultimate N.</summary>
    [Description("Ultimate N")]
    PRODUCT_ULTIMATE_N = 28,

    /// <summary>Web Server (core installation).</summary>
    [Description("Web Server (core installation)")]
    PRODUCT_WEB_SERVER_CORE = 29,

    /// <summary>Windows Essential Business Server Management Server.</summary>
    [Description("Windows Essential Business Server Management Server")]
    PRODUCT_MEDIUMBUSINESS_SERVER_MANAGEMENT = 30,

    /// <summary>Windows Essential Business Server Security Server.</summary>
    [Description("Windows Essential Business Server Security Server")]
    PRODUCT_MEDIUMBUSINESS_SERVER_SECURITY = 31,

    /// <summary>Windows Essential Business Server Messaging Server.</summary>
    [Description("Windows Essential Business Server Messaging Server")]
    PRODUCT_MEDIUMBUSINESS_SERVER_MESSAGING = 32,

    /// <summary>Server Foundation.</summary>
    [Description("Server Foundation")]
    PRODUCT_SERVER_FOUNDATION = 33,

    /// <summary>Windows Home Server.</summary>
    [Description("Windows Home Server")]
    PRODUCT_HOME_PREMIUM_SERVER = 34,

    /// <summary>Windows Server without Hyper-V for Windows Essential Server Solutions.</summary>
    [Description("Windows Server without Hyper-V for Windows Essential Server Solutions")]
    PRODUCT_SERVER_FOR_SMALLBUSINESS_V = 35,

    /// <summary>Server Standard without Hyper-V.</summary>
    [Description("Server Standard without Hyper-V")]
    PRODUCT_STANDARD_SERVER_V = 36,

    /// <summary>Server Datacenter without Hyper-V (full installation).</summary>
    [Description("Server Datacenter without Hyper-V (full installation)")]
    PRODUCT_DATACENTER_SERVER_V = 37,

    /// <summary>Server Enterprise without Hyper-V (full installation).</summary>
    [Description("Server Enterprise without Hyper-V (full installation)")]
    PRODUCT_ENTERPRISE_SERVER_V = 38,

    /// <summary>Server Datacenter without Hyper-V (core installation).</summary>
    [Description("Server Datacenter without Hyper-V (core installation)")]
    PRODUCT_DATACENTER_SERVER_CORE_V = 39,

    /// <summary>Server Standard without Hyper-V (core installation).</summary>
    [Description("Server Standard without Hyper-V (core installation)")]
    PRODUCT_STANDARD_SERVER_CORE_V = 40,

    /// <summary>Server Enterprise without Hyper-V (core installation).</summary>
    [Description("Server Enterprise without Hyper-V (core installation)")]
    PRODUCT_ENTERPRISE_SERVER_CORE_V = 41,

    /// <summary>Microsoft Hyper-V Server.</summary>
    [Description("Microsoft Hyper-V Server")]
    PRODUCT_HYPERV = 42,

    /// <summary>Storage Server Express (core installation).</summary>
    [Description("Storage Server Express (core installation)")]
    PRODUCT_STORAGE_EXPRESS_SERVER_CORE = 43,

    /// <summary>Storage Server Standard (core installation).</summary>
    [Description("Storage Server Standard (core installation)")]
    PRODUCT_STORAGE_STANDARD_SERVER_CORE = 44,

    /// <summary>Storage Server Workgroup (core installation).</summary>
    [Description("Storage Server Workgroup (core installation)")]
    PRODUCT_STORAGE_WORKGROUP_SERVER_CORE = 45,

    /// <summary>Storage Server Enterprise (core installation).</summary>
    [Description("Storage Server Enterprise (core installation)")]
    PRODUCT_STORAGE_ENTERPRISE_SERVER_CORE = 46,

    /// <summary>Starter N.</summary>
    [Description("Starter N")]
    PRODUCT_STARTER_N = 47,

    /// <summary>The Professional value.</summary>
    [Description("Professional")]
    PRODUCT_PROFESSIONAL = 48,

    /// <summary>Professional N.</summary>
    [Description("Professional N")]
    PRODUCT_PROFESSIONAL_N = 49,

    /// <summary>Windows Small Business Server.</summary>
    [Description("Windows Small Business Server")]
    PRODUCT_SB_SOLUTION_SERVER = 50,

    /// <summary>Server For SB Solutions.</summary>
    [Description("Server For SB Solutions")]
    PRODUCT_SERVER_FOR_SB_SOLUTIONS = 51,

    /// <summary>Server Solutions Premium.</summary>
    [Description("Server Solutions Premium")]
    PRODUCT_STANDARD_SERVER_SOLUTIONS = 52,

    /// <summary>Server Solutions Premium (core installation).</summary>
    [Description("Server Solutions Premium (core installation)")]
    PRODUCT_STANDARD_SERVER_SOLUTIONS_CORE = 53,

    /// <summary>Server For SB Solutions EM.</summary>
    [Description("Server For SB Solutions EM")]
    PRODUCT_SB_SOLUTION_SERVER_EM = 54,

    /// <summary>Server For SB Solutions EM.</summary>
    [Description("Server For SB Solutions EM")]
    PRODUCT_SERVER_FOR_SB_SOLUTIONS_EM = 55,

    /// <summary>Windows MultiPoint Server.</summary>
    [Description("Windows MultiPoint Server")]
    PRODUCT_SOLUTION_EMBEDDEDSERVER = 56,

    /// <summary>Windows MultiPoint Server (core installation).</summary>
    [Description("Windows MultiPoint Server (core installation)")]
    PRODUCT_SOLUTION_EMBEDDEDSERVER_CORE = 57,

    /// <summary>Professional Embedded.</summary>
    [Description("Professional Embedded")]
    PRODUCT_PROFESSIONAL_EMBEDDED = 58,

    /// <summary>Windows Essential Server Solution Management.</summary>
    [Description("Windows Essential Server Solution Management")]
    PRODUCT_ESSENTIALBUSINESS_SERVER_MGMT = 59,

    /// <summary>Windows Essential Server Solution Additional.</summary>
    [Description("Windows Essential Server Solution Additional")]
    PRODUCT_ESSENTIALBUSINESS_SERVER_ADDL = 60,

    /// <summary>Windows Essential Server Solution Management SVC.</summary>
    [Description("Windows Essential Server Solution Management SVC")]
    PRODUCT_ESSENTIALBUSINESS_SERVER_MGMTSVC = 61,

    /// <summary>Windows Essential Server Solution Additional SVC.</summary>
    [Description("Windows Essential Server Solution Additional SVC")]
    PRODUCT_ESSENTIALBUSINESS_SERVER_ADDLSVC = 62,

    /// <summary>Small Business Server Premium (core installation).</summary>
    [Description("Small Business Server Premium (core installation)")]
    PRODUCT_SMALLBUSINESS_SERVER_PREMIUM_CORE = 63,

    /// <summary>Server Hyper Core V.</summary>
    [Description("Server Hyper Core V")]
    PRODUCT_CLUSTER_SERVER_V = 64,

    /// <summary>The Embedded value.</summary>
    [Description("Embedded")]
    PRODUCT_EMBEDDED = 65,

    /// <summary>Starter E.</summary>
    [Description("Starter E")]
    PRODUCT_STARTER_E = 66,

    /// <summary>Home Basic E.</summary>
    [Description("Home Basic E")]
    PRODUCT_HOME_BASIC_E = 67,

    /// <summary>Home Premium E.</summary>
    [Description("Home Premium E")]
    PRODUCT_HOME_PREMIUM_E = 68,

    /// <summary>Professional E.</summary>
    [Description("Professional E")]
    PRODUCT_PROFESSIONAL_E = 69,

    /// <summary>Enterprise E.</summary>
    [Description("Enterprise E")]
    PRODUCT_ENTERPRISE_E = 70,

    /// <summary>Ultimate E.</summary>
    [Description("Ultimate E")]
    PRODUCT_ULTIMATE_E = 71,

    /// <summary>Enterprice Evaluation.</summary>
    [Description("Enterprice Evaluation")]
    PRODUCT_ENTERPRISE_EVALUATION = 72,

    /// <summary>Windows MultiPoint Server Standard (full installation).</summary>
    [Description("Windows MultiPoint Server Standard (full installation)")]
    PRODUCT_MULTIPOINT_STANDARD_SERVER = 76,

    /// <summary>Windows MultiPoint Server Premium (full installation).</summary>
    [Description("Windows MultiPoint Server Premium (full installation)")]
    PRODUCT_MULTIPOINT_PREMIUM_SERVER = 77,

    /// <summary>Server Standard (evaluation installation).</summary>
    [Description("Server Standard (evaluation installation)")]
    PRODUCT_STANDARD_EVALUATION_SERVER = 79,

    /// <summary>Server Datacenter (evaluation installation).</summary>
    [Description("Server Datacenter (evaluation installation)")]
    PRODUCT_DATACENTER_EVALUATION_SERVER = 80,

    /// <summary>Enterprise N Evaluation.</summary>
    [Description("Enterprise N Evaluation")]
    PRODUCT_ENTERPRISE_N_EVALUATION = 84,

    /// <summary>Embedded Automotive.</summary>
    [Description("Embedded Automotive")]
    PRODUCT_EMBEDDED_AUTOMOTIVE = 85,

    /// <summary>Embedded Industry A.</summary>
    [Description("Embedded Industry A")]
    PRODUCT_EMBEDDED_INDUSTRY_A = 86,

    /// <summary>Thin PC.</summary>
    [Description("Thin PC")]
    PRODUCT_THINPC = 87,

    /// <summary>Embedded A.</summary>
    [Description("Embedded A")]
    PRODUCT_EMBEDDED_A = 88,

    /// <summary>Embedded Industry.</summary>
    [Description("Embedded Industry")]
    PRODUCT_EMBEDDED_INDUSTRY = 89,

    /// <summary>Embedded E.</summary>
    [Description("Embedded E")]
    PRODUCT_EMBEDDED_E = 90,

    /// <summary>Embedded Industry E.</summary>
    [Description("Embedded Industry E")]
    PRODUCT_EMBEDDED_INDUSTRY_E = 91,

    /// <summary>Embedded Industry A E.</summary>
    [Description("Embedded Industry A E")]
    PRODUCT_EMBEDDED_INDUSTRY_A_E = 92,

    /// <summary>Storage Server Workgroup (evaluation installation).</summary>
    [Description("Storage Server Workgroup (evaluation installation)")]
    PRODUCT_STORAGE_WORKGROUP_EVALUATION_SERVER = 95,

    /// <summary>Storage Server Standard (evaluation installation).</summary>
    [Description("Storage Server Standard (evaluation installation)")]
    PRODUCT_STORAGE_STANDARD_EVALUATION_SERVER = 96,

    /// <summary>Core ARM.</summary>
    [Description("Core ARM")]
    PRODUCT_CORE_ARM = 97,

    /// <summary>Core N.</summary>
    [Description("Core N")]
    PRODUCT_CORE_N = 98,

    /// <summary>Home China.</summary>
    [Description("Home China")]
    PRODUCT_CORE_COUNTRYSPECIFIC = 99,

    /// <summary>Home Single Language.</summary>
    [Description("Home Single Language")]
    PRODUCT_CORE_SINGLELANGUAGE = 100,

    /// <summary>The Home value.</summary>
    [Description("Home")]
    PRODUCT_CORE = 101,

    /// <summary>Professional with Media Center.</summary>
    [Description("Professional with Media Center")]
    PRODUCT_PROFESSIONAL_WMC = 103,

    /// <summary>The Mobile value.</summary>
    [Description("Mobile")]
    PRODUCT_MOBILE_CORE = 104,

    /// <summary>Embedded Industry (evaluation installation).</summary>
    [Description("Embedded Industry (evaluation installation)")]
    PRODUCT_EMBEDDED_INDUSTRY_EVAL = 105,

    /// <summary>Embedded Industry E (evaluation installation).</summary>
    [Description("Embedded Industry E (evaluation installation)")]
    PRODUCT_EMBEDDED_INDUSTRY_E_EVAL = 106,

    /// <summary>Embedded (evaluation installation).</summary>
    [Description("Embedded (evaluation installation)")]
    PRODUCT_EMBEDDED_EVAL = 107,

    /// <summary>Embedded E (evaluation installation).</summary>
    [Description("Embedded E (evaluation installation)")]
    PRODUCT_EMBEDDED_E_EVAL = 108,

    /// <summary>Nano Server.</summary>
    [Description("Nano Server")]
    PRODUCT_NANO_SERVER = 109,

    /// <summary>Cloud storage server.</summary>
    [Description("Cloud storage server")]
    PRODUCT_CLOUD_STORAGE_SERVER = 110,

    /// <summary>Core Connected.</summary>
    [Description("Core Connected")]
    PRODUCT_CORE_CONNECTED = 111,

    /// <summary>Professional Student.</summary>
    [Description("Professional Student")]
    PRODUCT_PROFESSIONAL_STUDENT = 112,

    /// <summary>Core Connected N.</summary>
    [Description("Core Connected N")]
    PRODUCT_CORE_CONNECTED_N = 113,

    /// <summary>Professional Student N.</summary>
    [Description("Professional Student N")]
    PRODUCT_PROFESSIONAL_STUDENT_N = 114,

    /// <summary>Core Connected Single Language.</summary>
    [Description("Core Connected Single Language")]
    PRODUCT_CORE_CONNECTED_SINGLELANGUAGE = 115,

    /// <summary>Core Connected China.</summary>
    [Description("Core Connected China")]
    PRODUCT_CORE_CONNECTED_COUNTRYSPECIFIC = 116,

    /// <summary>Connected Car.</summary>
    [Description("Connected Car")]
    PRODUCT_CONNECTED_CAR = 117,

    /// <summary>Industry Handeld.</summary>
    [Description("Industry Handeld")]
    PRODUCT_INDUSTRY_HANDHELD = 118,

    /// <summary>PPI Professional.</summary>
    [Description("PPI Professional")]
    PRODUCT_PPI_PRO = 119,

    /// <summary>ARM64 Sever.</summary>
    [Description("ARM64 Sever")]
    PRODUCT_ARM64_SERVER = 120,

    /// <summary>The Education value.</summary>
    [Description("Education")]
    PRODUCT_EDUCATION = 121,

    /// <summary>Education N.</summary>
    [Description("Education N")]
    PRODUCT_EDUCATION_N = 122,

    /// <summary>IoT Core.</summary>
    [Description("IoT Core")]
    PRODUCT_IOTUAP = 123,

    /// <summary>Cloud Host infrastructure Server.</summary>
    [Description("Cloud Host infrastructure Server")]
    PRODUCT_CLOUD_HOST_INFRASTRUCTURE_SERVER = 124,

    /// <summary>Enterprise LTSB.</summary>
    [Description("Enterprise LTSB")]
    PRODUCT_ENTERPRISE_S = 125,

    /// <summary>Windows 10 Enterprise 2015 LTSB N.</summary>
    [Description("Windows 10 Enterprise 2015 LTSB N")]
    PRODUCT_ENTERPRISE_S_N = 126,

    /// <summary>Professional S.</summary>
    [Description("Professional S")]
    PRODUCT_PROFESSIONAL_S = 127,

    /// <summary>Professional LTSB N.</summary>
    [Description("Professional LTSB N")]
    PRODUCT_PROFESSIONAL_S_N = 128,

    /// <summary>Windows 10 Enterprise 2015 LTSB Evaluation.</summary>
    [Description("Windows 10 Enterprise 2015 LTSB Evaluation")]
    PRODUCT_ENTERPRISE_S_EVALUATION = 129,

    /// <summary>Windows 10 Enterprise 2015 LTSB N Evaluation.</summary>
    [Description("Windows 10 Enterprise 2015 LTSB N Evaluation")]
    PRODUCT_ENTERPRISE_S_N_EVALUATION = 130,

    /// <summary>IoT Core Commercial.</summary>
    [Description("IoT Core Commercial")]
    PRODUCT_IOTUAPCOMMERCIAL = 131,

    /// <summary>Windows 10 Holographic.</summary>
    [Description("Windows 10 Holographic")]
    PRODUCT_HOLOGRAPHIC = 135,

    /// <summary>Windows 10 Holographic for Business.</summary>
    [Description("Windows 10 Holographic for Business")]
    PRODUCT_HOLOGRAPHIC_BUSINESS = 136,

    /// <summary>Professional Single Language.</summary>
    [Description("Professional Single Language")]
    PRODUCT_PRO_SINGLE_LANGUAGE = 138,

    /// <summary>Professional China.</summary>
    [Description("Professional China")]
    PRODUCT_PRO_CHINA = 139,

    /// <summary>Enterprise Subscription.</summary>
    [Description("Enterprise Subscription")]
    PRODUCT_ENTERPRISE_SUBSCRIPTION = 140,

    /// <summary>Enterprise Subscription N.</summary>
    [Description("Enterprise Subscription N")]
    PRODUCT_ENTERPRISE_SUBSCRIPTION_N = 141,

    /// <summary>Server Datacenter (Nano Server installation).</summary>
    [Description("Server Datacenter (Nano Server installation)")]
    PRODUCT_DATACENTER_NANO_SERVER = 143,

    /// <summary>Server Standard (Nano Server installation).</summary>
    [Description("Server Standard (Nano Server installation)")]
    PRODUCT_STANDARD_NANO_SERVER = 144,

    /// <summary>Server Datacenter, Semi-Annual Channel (core installation).</summary>
    [Description("Server Datacenter, Semi-Annual Channel (core installation)")]
    PRODUCT_DATACENTER_A_SERVER_CORE = 145,

    /// <summary>Server Standard, Semi-Annual Channel (core installation).</summary>
    [Description("Server Standard, Semi-Annual Channel (core installation)")]
    PRODUCT_STANDARD_A_SERVER_CORE = 146,

    /// <summary>Windows Server Datacenter (core installation).</summary>
    [Description("Windows Server Datacenter (core installation)")]
    PRODUCT_DATACENTER_WS_SERVER_CORE = 147,

    /// <summary>Windows Server Standard (core installation).</summary>
    [Description("Windows Server Standard (core installation)")]
    PRODUCT_STANDARD_WS_SERVER_CORE = 148,

    /// <summary>Utility virtual machine.</summary>
    [Description("Utility virtual machine")]
    PRODUCT_UTILITY_VM = 149,

    /// <summary>Server Datacenter (evaluation core installation).</summary>
    [Description("Server Datacenter (evaluation core installation)")]
    PRODUCT_DATACENTER_EVALUATION_SERVER_CORE = 159,

    /// <summary>Server Standard (evaluation core installation).</summary>
    [Description("Server Standard (evaluation core installation)")]
    PRODUCT_STANDARD_EVALUATION_SERVER_CORE = 160,

    /// <summary>Pro for Workstations.</summary>
    [Description("Pro for Workstations")]
    PRODUCT_PRO_WORKSTATION = 161,

    /// <summary>Pro for Workstations N.</summary>
    [Description("Pro for Workstations N")]
    PRODUCT_PRO_WORKSTATION_N = 162,

    /// <summary>Pro Education.</summary>
    [Description("Pro Education")]
    PRODUCT_PRO_FOR_EDUCATION = 164,

    /// <summary>Pro Education N.</summary>
    [Description("Pro Education N")]
    PRODUCT_PRO_FOR_EDUCATION_N = 165,

    /// <summary>Azure Server (core installation).</summary>
    [Description("Azure Server (core installation)")]
    PRODUCT_AZURE_SERVER_CORE = 168,

    /// <summary>Azure Nano Server.</summary>
    [Description("Azure Nano Server")]
    PRODUCT_AZURE_NANO_SERVER = 169,

    /// <summary>Enterprise G.</summary>
    [Description("Enterprise G")]
    PRODUCT_ENTERPRISEG = 171,

    /// <summary>Enterprise G N.</summary>
    [Description("Enterprise G N")]
    PRODUCT_ENTERPRISEGN = 172,

    /// <summary>Enterprise multi-session.</summary>
    [Description("Enterprise multi-session")]
    PRODUCT_SERVERRDSH = 175,

    /// <summary>Windows 10 S.</summary>
    [Description("Windows 10 S")]
    PRODUCT_CLOUD = 178,

    /// <summary>Windows 10 S N.</summary>
    [Description("Windows 10 S N")]
    PRODUCT_CLOUDN = 179,

    /// <summary>Hub operating system.</summary>
    [Description("Hub operating system")]
    PRODUCT_HUBOS = 180,

    /// <summary>OneCore update operating system.</summary>
    [Description("OneCore update operating system")]
    PRODUCT_ONECOREUPDATEOS = 182,

    /// <summary>Cloud E.</summary>
    [Description("Cloud E")]
    PRODUCT_CLOUDE = 183,

    /// <summary>IoT operating system.</summary>
    [Description("IoT operating system")]
    PRODUCT_IOTOS = 185,

    /// <summary>Cloud E N.</summary>
    [Description("Cloud E N")]
    PRODUCT_CLOUDEN = 186,

    /// <summary>IoT Edge operating system.</summary>
    [Description("IoT Edge operating system")]
    PRODUCT_IOTEDGEOS = 187,

    /// <summary>IoT Enterprise.</summary>
    [Description("IoT Enterprise")]
    PRODUCT_IOTENTERPRISE = 188,

    /// <summary>Windows Lite.</summary>
    [Description("Windows Lite")]
    PRODUCT_LITE = 189,

    /// <summary>IoT Enterprise S.</summary>
    [Description("IoT Enterprise S")]
    PRODUCT_IOTENTERPRISES = 191,

    /// <summary>Xbox system operating system.</summary>
    [Description("Xbox system operating system")]
    PRODUCT_XBOX_SYSTEMOS = 192,

    /// <summary>Xbox game operating system.</summary>
    [Description("Xbox game operating system")]
    PRODUCT_XBOX_GAMEOS = 194,

    /// <summary>Xbox ERA operating system.</summary>
    [Description("Xbox ERA operating system")]
    PRODUCT_XBOX_ERAOS = 195,

    /// <summary>Xbox Durango host operating system.</summary>
    [Description("Xbox Durango host operating system")]
    PRODUCT_XBOX_DURANGOHOSTOS = 196,

    /// <summary>Xbox Scarlett host operating system.</summary>
    [Description("Xbox Scarlett host operating system")]
    PRODUCT_XBOX_SCARLETTHOSTOS = 197,

    /// <summary>Xbox Keystone operating system.</summary>
    [Description("Xbox Keystone operating system")]
    PRODUCT_XBOX_KEYSTONE = 198,

    /// <summary>Azure Server cloud host.</summary>
    [Description("Azure Server cloud host")]
    PRODUCT_AZURE_SERVER_CLOUDHOST = 199,

    /// <summary>Azure Server CloudMOS.</summary>
    [Description("Azure Server CloudMOS")]
    PRODUCT_AZURE_SERVER_CLOUDMOS = 200,

    /// <summary>Windows SE N.</summary>
    [Description("Windows SE N")]
    PRODUCT_CLOUDEDITIONN = 202,

    /// <summary>Windows SE.</summary>
    [Description("Windows SE")]
    PRODUCT_CLOUDEDITION = 203,

    /// <summary>Windows validation operating system.</summary>
    [Description("Windows validation operating system")]
    PRODUCT_VALIDATION = 204,

    /// <summary>IoT Enterprise S K.</summary>
    [Description("IoT Enterprise S K")]
    PRODUCT_IOTENTERPRISESK = 205,

    /// <summary>IoT Enterprise K.</summary>
    [Description("IoT Enterprise K")]
    PRODUCT_IOTENTERPRISEK = 206,

    /// <summary>IoT Enterprise S (evaluation installation).</summary>
    [Description("IoT Enterprise S (evaluation installation)")]
    PRODUCT_IOTENTERPRISESEVAL = 207,

    /// <summary>Azure Server agent bridge.</summary>
    [Description("Azure Server agent bridge")]
    PRODUCT_AZURE_SERVER_AGENTBRIDGE = 208,

    /// <summary>Azure Server Nano host.</summary>
    [Description("Azure Server Nano host")]
    PRODUCT_AZURE_SERVER_NANOHOST = 209,

    /// <summary>The PRODUCT_WNC value.</summary>
    [Description("The PRODUCT_WNC value")]
    PRODUCT_WNC = 210,

    /// <summary>Azure Stack HCI (core installation).</summary>
    [Description("Azure Stack HCI (core installation)")]
    PRODUCT_AZURESTACKHCI_SERVER_CORE = 406,

    /// <summary>Server Datacenter: Azure Edition.</summary>
    [Description("Server Datacenter: Azure Edition")]
    PRODUCT_DATACENTER_SERVER_AZURE_EDITION = 407,

    /// <summary>Server Datacenter: Azure Edition (core installation).</summary>
    [Description("Server Datacenter: Azure Edition (core installation)")]
    PRODUCT_DATACENTER_SERVER_CORE_AZURE_EDITION = 408,

    /// <summary>Windows Server Datacenter: Azure Edition (core installation).</summary>
    [Description("Windows Server Datacenter: Azure Edition (core installation)")]
    PRODUCT_DATACENTER_WS_SERVER_CORE_AZURE_EDITION = 409,
}
