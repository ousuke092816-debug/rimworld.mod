window.WIKI_GEAR_SWARM = {
    "sources":  [
                    "Docs/PlayerGuide/05_ReductionSwarmCountermeasures_JA.md",
                    "Docs/PlayerGuide/05_ReductionSwarmCountermeasures_EN.md",
                    "Tools/ReviewedContent/Inheritance.Core/Defs/Inheritance_17/449a-SixCultureHeirlooms_Defs.xml",
                    "Tools/Enrich-StagedContent175037.ps1"
                ],
    "weapons":  [
                    {
                        "id":  "INH_Wep_ForgeShotgun",
                        "culture":  "Forge",
                        "projectile":  "Bullet_Shotgun",
                        "warmup":  0.9,
                        "range":  16,
                        "burst":  1,
                        "burstIntervalTicks":  10,
                        "cost":  {
                                     "ComponentIndustrial":  2,
                                     "Steel":  55
                                 }
                    },
                    {
                        "id":  "INH_Wep_IrontreeBlowgun",
                        "culture":  "Irontree",
                        "projectile":  "Arrow_Short",
                        "warmup":  0.85,
                        "range":  22,
                        "burst":  2,
                        "burstIntervalTicks":  10,
                        "cost":  {
                                     "WoodLog":  40
                                 }
                    },
                    {
                        "id":  "INH_Wep_SkymarkRifle",
                        "culture":  "Skymark",
                        "projectile":  "Bullet_SniperRifle",
                        "warmup":  2.2,
                        "range":  40,
                        "burst":  1,
                        "burstIntervalTicks":  10,
                        "cost":  {
                                     "ComponentIndustrial":  4,
                                     "Steel":  60
                                 }
                    },
                    {
                        "id":  "INH_Wep_StarmoundEchoGun",
                        "culture":  "Starmound",
                        "projectile":  "Bullet_AssaultRifle",
                        "warmup":  1.4,
                        "range":  30,
                        "burst":  3,
                        "burstIntervalTicks":  10,
                        "cost":  {
                                     "ComponentIndustrial":  3,
                                     "Steel":  65
                                 }
                    },
                    {
                        "id":  "INH_Wep_TideringWaterJet",
                        "culture":  "Tidering",
                        "projectile":  "Bullet_HeavySMG",
                        "warmup":  1,
                        "range":  23,
                        "burst":  3,
                        "burstIntervalTicks":  10,
                        "cost":  {
                                     "ComponentIndustrial":  4,
                                     "Steel":  55
                                 }
                    },
                    {
                        "id":  "INH_Wep_WhitecrownBow",
                        "culture":  "Whitecrown",
                        "projectile":  "Arrow_Great",
                        "warmup":  1.6,
                        "range":  31,
                        "burst":  1,
                        "burstIntervalTicks":  10,
                        "cost":  {
                                     "Steel":  15,
                                     "WoodLog":  45
                                 }
                    }
                ],
    "buildings":  [
                      {
                          "id":  "INH_Arch_ForgeAnvil",
                          "culture":  "Forge",
                          "properties":  "Beauty=\"2\";  Facility=@{ Stat=\"WorkTableWorkSpeedFactor\"; Val=\"0.10\"; Dist=\"5\" }"
                      },
                      {
                          "id":  "INH_Arch_ForgeFurnace",
                          "culture":  "Forge",
                          "properties":  "Ticker=\"Normal\"; Heat=@{ PerSec=\"22\"; MaxTemp=\"38\" }; Glow=@{ R=\"5\"; Col=\"(255,155,70,0)\" }"
                      },
                      {
                          "id":  "INH_Arch_ForgeGenerator",
                          "culture":  "Forge",
                          "properties":  "Ticker=\"Normal\"; PowerPlant=\"-850\"; Heat=@{ PerSec=\"12\"; MaxTemp=\"34\" }"
                      },
                      {
                          "id":  "INH_Arch_ForgeShieldWall",
                          "culture":  "Forge",
                          "properties":  "Fill=\"1\"; PathCost=\"50\"; Hp=\"480\"; Flamm=\"0\""
                      },
                      {
                          "id":  "INH_Arch_IrontreeBed",
                          "culture":  "Irontree",
                          "properties":  "Clean=\"1\";   Facility=@{ Stat=\"MedicalTendQualityOffset\"; Val=\"0.06\"; Dist=\"4\" }"
                      },
                      {
                          "id":  "INH_Arch_IrontreeFence",
                          "culture":  "Irontree",
                          "properties":  "Fill=\"0.55\"; Passability=\"PassThroughOnly\"; PathCost=\"42\"; Hp=\"260\"; Beauty=\"4\""
                      },
                      {
                          "id":  "INH_Arch_IrontreeGreenhouse",
                          "culture":  "Irontree",
                          "properties":  "Ticker=\"Normal\"; Power=\"220\"; Glow=@{ R=\"7\"; Col=\"(220,255,200,0)\"; Over=\"5.5\" }"
                      },
                      {
                          "id":  "INH_Arch_IrontreeVat",
                          "culture":  "Irontree",
                          "properties":  "Beauty=\"3\";  Facility=@{ Stat=\"WorkTableWorkSpeedFactor\"; Val=\"0.08\"; Dist=\"5\" }"
                      },
                      {
                          "id":  "INH_Arch_SkymarkBench",
                          "culture":  "Skymark",
                          "properties":  "Beauty=\"3\";  Facility=@{ Stat=\"WorkTableWorkSpeedFactor\"; Val=\"0.10\"; Dist=\"5\" }"
                      },
                      {
                          "id":  "INH_Arch_SkymarkFrame",
                          "culture":  "Skymark",
                          "properties":  "Beauty=\"8\";  Hp=\"200\""
                      },
                      {
                          "id":  "INH_Arch_SkymarkSignal",
                          "culture":  "Skymark",
                          "properties":  "Ticker=\"Normal\"; Glow=@{ R=\"8\"; Col=\"(180,235,255,0)\" }; Beauty=\"5\""
                      },
                      {
                          "id":  "INH_Arch_SkymarkTower",
                          "culture":  "Skymark",
                          "properties":  "Ticker=\"Normal\"; Glow=@{ R=\"6\"; Col=\"(210,235,255,0)\" }; Facility=@{ Stat=\"ResearchSpeedFactor\"; Val=\"0.10\"; Dist=\"8\" }"
                      },
                      {
                          "id":  "INH_Arch_StarmoundAnchorLamp",
                          "culture":  "Starmound",
                          "properties":  "Ticker=\"Normal\"; Power=\"25\"; Glow=@{ R=\"12\"; Col=\"(255,228,160,0)\" }; Beauty=\"8\""
                      },
                      {
                          "id":  "INH_Arch_StarmoundArchive",
                          "culture":  "Starmound",
                          "properties":  "Beauty=\"10\"; Facility=@{ Stat=\"ResearchSpeedFactor\"; Val=\"0.12\"; Dist=\"7\" }"
                      },
                      {
                          "id":  "INH_Arch_StarmoundRepairBench",
                          "culture":  "Starmound",
                          "properties":  "Beauty=\"3\";  Facility=@{ Stat=\"WorkTableWorkSpeedFactor\"; Val=\"0.10\"; Dist=\"5\" }"
                      },
                      {
                          "id":  "INH_Arch_StarmoundSteleWall",
                          "culture":  "Starmound",
                          "properties":  "Fill=\"1\"; PathCost=\"50\"; Hp=\"560\"; Beauty=\"6\"; Flamm=\"0\""
                      },
                      {
                          "id":  "INH_Arch_TideringBasin",
                          "culture":  "Tidering",
                          "properties":  "Ticker=\"Normal\"; Beauty=\"12\"; Clean=\"2\"; Heat=@{ PerSec=\"-10\"; MinTemp=\"18\" }"
                      },
                      {
                          "id":  "INH_Arch_TideringPurifier",
                          "culture":  "Tidering",
                          "properties":  "Ticker=\"Normal\"; Power=\"85\"; Clean=\"2\"; Facility=@{ Stat=\"MedicalTendQualityOffset\"; Val=\"0.05\"; Dist=\"6\" }"
                      },
                      {
                          "id":  "INH_Arch_TideringRack",
                          "culture":  "Tidering",
                          "properties":  "Beauty=\"3\";  Facility=@{ Stat=\"WorkTableWorkSpeedFactor\"; Val=\"0.08\"; Dist=\"5\" }"
                      },
                      {
                          "id":  "INH_Arch_TideringSeawall",
                          "culture":  "Tidering",
                          "properties":  "Fill=\"1\"; PathCost=\"50\"; Hp=\"520\"; Flamm=\"0\""
                      },
                      {
                          "id":  "INH_Arch_WhitecrownFloor",
                          "culture":  "Whitecrown",
                          "properties":  "Ticker=\"Normal\"; Beauty=\"8\"; Clean=\"1\"; Heat=@{ PerSec=\"14\"; MaxTemp=\"24\" }"
                      },
                      {
                          "id":  "INH_Arch_WhitecrownRack",
                          "culture":  "Whitecrown",
                          "properties":  "Beauty=\"3\";  Facility=@{ Stat=\"WorkTableWorkSpeedFactor\"; Val=\"0.08\"; Dist=\"5\" }"
                      },
                      {
                          "id":  "INH_Arch_WhitecrownTable",
                          "culture":  "Whitecrown",
                          "properties":  "Beauty=\"15\"; Hp=\"320\""
                      },
                      {
                          "id":  "INH_Arch_WhitecrownWatchtower",
                          "culture":  "Whitecrown",
                          "properties":  "Ticker=\"Normal\"; Fill=\"0.65\"; PathCost=\"45\"; Hp=\"460\"; Glow=@{ R=\"9\"; Col=\"(255,244,210,0)\" }"
                      }
                  ],
    "heirlooms":  [
                      {
                          "id":  "INH_Heirloom_StarmoundStele",
                          "culture":  "Starmound",
                          "name":  {
                                       "en":  "Starmound stele shard",
                                       "ja":  "星墓の碑片"
                                   },
                          "description":  {
                                              "en":  "A carefully made stele shard kept by a Starmound family. Its history belongs to the people who carry it.",
                                              "ja":  "星墓の家族が受け継いできた、丁寧な手仕事による碑片。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_StarmoundLamp",
                          "culture":  "Starmound",
                          "name":  {
                                       "en":  "Starmound vigil lamp",
                                       "ja":  "星墓の灯"
                                   },
                          "description":  {
                                              "en":  "A carefully made vigil lamp kept by a Starmound family. Its history belongs to the people who carry it.",
                                              "ja":  "星墓の家族が受け継いできた、丁寧な手仕事による灯。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_StarmoundSeal",
                          "culture":  "Starmound",
                          "name":  {
                                       "en":  "Starmound council seal",
                                       "ja":  "星墓の印"
                                   },
                          "description":  {
                                              "en":  "A carefully made council seal kept by a Starmound family. Its history belongs to the people who carry it.",
                                              "ja":  "星墓の家族が受け継いできた、丁寧な手仕事による印。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_IrontreeSeed",
                          "culture":  "Irontree",
                          "name":  {
                                       "en":  "Irontree seed vessel",
                                       "ja":  "鉄樹の種壺"
                                   },
                          "description":  {
                                              "en":  "A carefully made seed vessel kept by a Irontree family. Its history belongs to the people who carry it.",
                                              "ja":  "鉄樹の家族が受け継いできた、丁寧な手仕事による種壺。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_IrontreeRoot",
                          "culture":  "Irontree",
                          "name":  {
                                       "en":  "Irontree root token",
                                       "ja":  "鉄樹の根札"
                                   },
                          "description":  {
                                              "en":  "A carefully made root token kept by a Irontree family. Its history belongs to the people who carry it.",
                                              "ja":  "鉄樹の家族が受け継いできた、丁寧な手仕事による根札。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_IrontreeCup",
                          "culture":  "Irontree",
                          "name":  {
                                       "en":  "Irontree rootwood cup",
                                       "ja":  "鉄樹の杯"
                                   },
                          "description":  {
                                              "en":  "A carefully made rootwood cup kept by a Irontree family. Its history belongs to the people who carry it.",
                                              "ja":  "鉄樹の家族が受け継いできた、丁寧な手仕事による杯。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_ForgeHammer",
                          "culture":  "Forge",
                          "name":  {
                                       "en":  "Forge smith hammer",
                                       "ja":  "炉の槌"
                                   },
                          "description":  {
                                              "en":  "A carefully made smith hammer kept by a Forge family. Its history belongs to the people who carry it.",
                                              "ja":  "炉の家族が受け継いできた、丁寧な手仕事による槌。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_ForgeTongs",
                          "culture":  "Forge",
                          "name":  {
                                       "en":  "Forge hearth tongs",
                                       "ja":  "炉の火箸"
                                   },
                          "description":  {
                                              "en":  "A carefully made hearth tongs kept by a Forge family. Its history belongs to the people who carry it.",
                                              "ja":  "炉の家族が受け継いできた、丁寧な手仕事による火箸。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_ForgeGauge",
                          "culture":  "Forge",
                          "name":  {
                                       "en":  "Forge smith gauge",
                                       "ja":  "炉の尺度"
                                   },
                          "description":  {
                                              "en":  "A carefully made smith gauge kept by a Forge family. Its history belongs to the people who carry it.",
                                              "ja":  "炉の家族が受け継いできた、丁寧な手仕事による尺度。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_WhitecrownBrooch",
                          "culture":  "Whitecrown",
                          "name":  {
                                       "en":  "Whitecrown crown brooch",
                                       "ja":  "白冠の留め具"
                                   },
                          "description":  {
                                              "en":  "A carefully made crown brooch kept by a Whitecrown family. Its history belongs to the people who carry it.",
                                              "ja":  "白冠の家族が受け継いできた、丁寧な手仕事による留め具。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_WhitecrownSignet",
                          "culture":  "Whitecrown",
                          "name":  {
                                       "en":  "Whitecrown house signet",
                                       "ja":  "白冠の印章"
                                   },
                          "description":  {
                                              "en":  "A carefully made house signet kept by a Whitecrown family. Its history belongs to the people who carry it.",
                                              "ja":  "白冠の家族が受け継いできた、丁寧な手仕事による印章。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_WhitecrownRibbon",
                          "culture":  "Whitecrown",
                          "name":  {
                                       "en":  "Whitecrown ceremonial ribbon",
                                       "ja":  "白冠の飾り紐"
                                   },
                          "description":  {
                                              "en":  "A carefully made ceremonial ribbon kept by a Whitecrown family. Its history belongs to the people who carry it.",
                                              "ja":  "白冠の家族が受け継いできた、丁寧な手仕事による飾り紐。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_TideringKnot",
                          "culture":  "Tidering",
                          "name":  {
                                       "en":  "Tidering sailor knot",
                                       "ja":  "潮環の結び紐"
                                   },
                          "description":  {
                                              "en":  "A carefully made sailor knot kept by a Tidering family. Its history belongs to the people who carry it.",
                                              "ja":  "潮環の家族が受け継いできた、丁寧な手仕事による結び紐。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_TideringShell",
                          "culture":  "Tidering",
                          "name":  {
                                       "en":  "Tidering shell keepsake",
                                       "ja":  "潮環の貝飾り"
                                   },
                          "description":  {
                                              "en":  "A carefully made shell keepsake kept by a Tidering family. Its history belongs to the people who carry it.",
                                              "ja":  "潮環の家族が受け継いできた、丁寧な手仕事による貝飾り。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_TideringWeight",
                          "culture":  "Tidering",
                          "name":  {
                                       "en":  "Tidering tide weight",
                                       "ja":  "潮環の錘"
                                   },
                          "description":  {
                                              "en":  "A carefully made tide weight kept by a Tidering family. Its history belongs to the people who carry it.",
                                              "ja":  "潮環の家族が受け継いできた、丁寧な手仕事による錘。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_SkymarkLens",
                          "culture":  "Skymark",
                          "name":  {
                                       "en":  "Skymark survey lens",
                                       "ja":  "空標のレンズ"
                                   },
                          "description":  {
                                              "en":  "A carefully made survey lens kept by a Skymark family. Its history belongs to the people who carry it.",
                                              "ja":  "空標の家族が受け継いできた、丁寧な手仕事によるレンズ。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_SkymarkCompass",
                          "culture":  "Skymark",
                          "name":  {
                                       "en":  "Skymark wayfinder",
                                       "ja":  "空標の方位盤"
                                   },
                          "description":  {
                                              "en":  "A carefully made wayfinder kept by a Skymark family. Its history belongs to the people who carry it.",
                                              "ja":  "空標の家族が受け継いできた、丁寧な手仕事による方位盤。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      },
                      {
                          "id":  "INH_Heirloom_SkymarkMarker",
                          "culture":  "Skymark",
                          "name":  {
                                       "en":  "Skymark horizon marker",
                                       "ja":  "空標の標"
                                   },
                          "description":  {
                                              "en":  "A carefully made horizon marker kept by a Skymark family. Its history belongs to the people who carry it.",
                                              "ja":  "空標の家族が受け継いできた、丁寧な手仕事による標。その来歴は、これを携える人々とともにある。"
                                          },
                          "marketValue":  300,
                          "mass":  1,
                          "stackLimit":  1
                      }
                  ],
    "swarm":  {
                  "units":  [
                                {
                                    "id":  "Glider",
                                    "observation":  25,
                                    "name":  {
                                                 "en":  "Glider",
                                                 "ja":  "滑走体"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Scout; the codex suggests barricades and rapid fire against its thin armor.",
                                                         "ja":  "偵察役。薄い装甲と直線移動に対し、障害物と連射を勧める。"
                                                     }
                                },
                                {
                                    "id":  "Ingestor",
                                    "observation":  25,
                                    "name":  {
                                                 "en":  "Ingestor",
                                                 "ja":  "摂取体"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Mineral collector; focus fire from the flank while it works.",
                                                         "ja":  "鉱物を回収する役。作業中の側面集中射撃を勧める。"
                                                     }
                                },
                                {
                                    "id":  "MembraneShield",
                                    "observation":  50,
                                    "name":  {
                                                 "en":  "MembraneShield",
                                                 "ja":  "膜盾体"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Vanguard screen; the codex recommends melee or EMP and explosives against its veil.",
                                                         "ja":  "前衛の遮蔽役。近接や EMP・爆発による被膜への対処を勧める。"
                                                     }
                                },
                                {
                                    "id":  "PressureSpitter",
                                    "observation":  50,
                                    "name":  {
                                                 "en":  "PressureSpitter",
                                                 "ja":  "圧噴体"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Mid-range projector; break line of sight and shoot from range.",
                                                         "ja":  "中距離の噴射役。遮蔽物で射線を切り、遠距離から狙う。"
                                                     }
                                },
                                {
                                    "id":  "HardenedShell",
                                    "observation":  75,
                                    "name":  {
                                                 "en":  "HardenedShell",
                                                 "ja":  "硬化殻体"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Heavy breacher; the codex suggests penetration, blunt or thermal weapons.",
                                                         "ja":  "重装甲の突破役。高貫通、鈍器、熱量兵器を勧める。"
                                                     }
                                },
                                {
                                    "id":  "Carrier",
                                    "observation":  75,
                                    "name":  {
                                                 "en":  "Carrier",
                                                 "ja":  "担送体"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Resource transporter; intercept along its route.",
                                                         "ja":  "回収資源の輸送役。経路上での迎撃を勧める。"
                                                     }
                                },
                                {
                                    "id":  "NodeCommander",
                                    "observation":  100,
                                    "name":  {
                                                 "en":  "NodeCommander",
                                                 "ja":  "節指揮体"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Coordination unit; the codex recommends prioritizing it.",
                                                         "ja":  "群の統制役。図鑑では優先目標としている。"
                                                     }
                                },
                                {
                                    "id":  "GreatReductionBed",
                                    "observation":  100,
                                    "name":  {
                                                 "en":  "GreatReductionBed",
                                                 "ja":  "大還元床"
                                             },
                                    "codexTactics":  {
                                                         "en":  "Reclamation core; the codex recommends pacts and joint defense.",
                                                         "ja":  "回収中枢。図鑑では条約と共同防戦を勧める。"
                                                     }
                                }
                            ],
                  "phases":  [
                                 {
                                     "phase":  1,
                                     "minHealth":  0.75,
                                     "minInclusive":  true,
                                     "maxInclusive":  true,
                                     "maxHealth":  1
                                 },
                                 {
                                     "phase":  2,
                                     "minHealth":  0.5,
                                     "minInclusive":  true,
                                     "maxInclusive":  false,
                                     "maxHealth":  0.75
                                 },
                                 {
                                     "phase":  3,
                                     "minHealth":  0.25,
                                     "minInclusive":  true,
                                     "maxInclusive":  false,
                                     "maxHealth":  0.5
                                 },
                                 {
                                     "phase":  4,
                                     "minHealth":  0,
                                     "minInclusive":  true,
                                     "maxInclusive":  false,
                                     "maxHealth":  0.25
                                 }
                             ],
                  "phaseNote":  {
                                    "en":  "While parts are missing, the component restores one part every 60000 ticks by default. Verify attachment to the creature; phase-specific attacks are not established.",
                                    "ja":  "欠損部位がある間、コンポーネントは既定で60000 tickごとに一部位を復元します。個体への付与とフェーズ固有攻撃は確認してください。"
                                },
                  "notice":  {
                                 "en":  "Codex descriptions do not necessarily represent implemented abilities or weaknesses. NodeCommander uses a fallback if its dedicated kind is unavailable.",
                                 "ja":  "図鑑の描写は固有能力や弱点の実装を保証しません。節指揮体は専用個体がない場合に代替個体を使用します。"
                             }
              }
};
