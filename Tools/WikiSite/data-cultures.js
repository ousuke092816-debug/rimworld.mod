window.WIKI_CULTURES = {
    "cultures":  [
                     {
                         "support":  {
                                         "en":  "Gold",
                                         "ja":  "ゴールド"
                                     },
                         "name":  {
                                      "en":  "Starmound",
                                      "ja":  "星墓"
                                  },
                         "id":  "Starmound",
                         "focus":  {
                                       "en":  "Stone construction, mining, repairs",
                                       "ja":  "石材建築・採掘・修繕"
                                   }
                     },
                     {
                         "support":  {
                                         "en":  "Wood",
                                         "ja":  "木材"
                                     },
                         "name":  {
                                      "en":  "Irontree",
                                      "ja":  "鉄樹"
                                  },
                         "id":  "Irontree",
                         "focus":  {
                                       "en":  "Cultivation and herbal medicine",
                                       "ja":  "栽培・薬草医療"
                                   }
                     },
                     {
                         "support":  {
                                         "en":  "Components",
                                         "ja":  "コンポーネント"
                                     },
                         "name":  {
                                      "en":  "Forge",
                                      "ja":  "炉"
                                  },
                         "id":  "Forge",
                         "focus":  {
                                       "en":  "Power, smithing, metalwork",
                                       "ja":  "発電・鍛冶・金属加工"
                                   }
                     },
                     {
                         "support":  {
                                         "en":  "Cloth",
                                         "ja":  "布"
                                     },
                         "name":  {
                                      "en":  "Whitecrown",
                                      "ja":  "白冠"
                                  },
                         "id":  "Whitecrown",
                         "focus":  {
                                       "en":  "Cold-weather equipment and diplomacy",
                                       "ja":  "耐寒装備・外交調停"
                                   }
                     },
                     {
                         "support":  {
                                         "en":  "Chemfuel",
                                         "ja":  "化学燃料"
                                     },
                         "name":  {
                                      "en":  "Tidering",
                                      "ja":  "潮環"
                                  },
                         "id":  "Tidering",
                         "focus":  {
                                       "en":  "Purification, preserved food, trade",
                                       "ja":  "浄水・保存食・交易"
                                   }
                     },
                     {
                         "support":  {
                                         "en":  "Plasteel",
                                         "ja":  "プラスチール"
                                     },
                         "name":  {
                                      "en":  "Skymark",
                                      "ja":  "空標"
                                  },
                         "id":  "Skymark",
                         "focus":  {
                                       "en":  "Observation and precision work",
                                       "ja":  "観測・精密工作"
                                   }
                     }
                 ],
    "xenotypes":  [
                      {
                          "id":  "INH_Xeno_BioPurifier",
                          "name":  {
                                       "en":  "Bio purifier",
                                       "ja":  "生態浄化師"
                                   },
                          "description":  {
                                              "en":  "A purifier combining Irontree and Tidering cycles.",
                                              "ja":  "鉄樹と潮環の循環を組み合わせた改良型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  15,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Irontree_CompostCycle_Improved",
                                                      "INH_Gene_Tidering_PurifierCycle_Improved"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_CataclysmVanguard",
                          "name":  {
                                       "en":  "Cataclysm vanguard against the Reduction Swarm",
                                       "ja":  "対還元群前衛"
                                   },
                          "description":  {
                                              "en":  "A specialist built to withstand impacts and support the front line.",
                                              "ja":  "衝撃に耐え前線を支える専門型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  18,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Starmound_H7_AegisFrame",
                                                      "INH_Gene_Starmound_H7_VanguardArmor",
                                                      "INH_Gene_Whitecrown_H7_ArchiveSense",
                                                      "INH_Gene_Whitecrown_H7_ThreatAwareness"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_DeepArchiveSage",
                          "name":  {
                                       "en":  "Deep archive sage",
                                       "ja":  "深層記録賢者"
                                   },
                          "description":  {
                                              "en":  "A specialist in deep records and pattern recognition.",
                                              "ja":  "深層の記録と模様を読み解く専門型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  16,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Irontree_H7_ArchiveSense",
                                                      "INH_Gene_Irontree_H7_PatternRecognition",
                                                      "INH_Gene_Skymark_H7_ArchiveSense",
                                                      "INH_Gene_Skymark_H7_DeepRecall"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_Forge",
                          "name":  {
                                       "en":  "Forge people",
                                       "ja":  "炉の民"
                                   },
                          "description":  {
                                              "en":  "A basic inheritable type adapted to Forge life and environment.",
                                              "ja":  "炉の民の環境と暮らしに根ざした基礎遺伝子型。"
                                          },
                          "metabolism":  -1,
                          "geneCount":  15,
                          "inheritable":  true,
                          "representativeGenes":  [
                                                      "INH_Gene_Forge_FurnaceFrame_Base",
                                                      "INH_Gene_Forge_ThermalReserve_Base",
                                                      "INH_Gene_Forge_EmberVision_Base",
                                                      "INH_Gene_Forge_SmithGrip_Base"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_FortressArtificer",
                          "name":  {
                                       "en":  "Fortress artificer",
                                       "ja":  "重装要塞工"
                                   },
                          "description":  {
                                              "en":  "An artificer combining Starmound and Forge crafts.",
                                              "ja":  "星墓と炉の工作技術を組み合わせた改良型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  11,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Starmound_FortressCraft_Improved",
                                                      "INH_Gene_Forge_PrecisionCraft_Improved"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_FrontierExplorer",
                          "name":  {
                                       "en":  "Frontier explorer",
                                       "ja":  "辺境踏破型"
                                   },
                          "description":  {
                                              "en":  "An exploration type combining highland and coastal senses.",
                                              "ja":  "高地と海辺の感覚を組み合わせた探索用の改良型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  14,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Skymark_OxygenReserve_Improved",
                                                      "INH_Gene_Tidering_CurrentSense_Improved"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_HeavyArtificer",
                          "name":  {
                                       "en":  "Heavy artificer",
                                       "ja":  "重設工作型"
                                   },
                          "description":  {
                                              "en":  "A heavy work type combining masonry and smithing traits.",
                                              "ja":  "石工と鍛冶の資質を組み合わせた重作業用の改良型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  14,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Starmound_MasonryGrip_Improved",
                                                      "INH_Gene_Forge_SmithGrip_Improved"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_HorizonPathfinder",
                          "name":  {
                                       "en":  "Horizon pathfinder",
                                       "ja":  "遠境斥候"
                                   },
                          "description":  {
                                              "en":  "A scout combining Whitecrown and Skymark trailcraft.",
                                              "ja":  "白冠と空標の踏破技術を組み合わせた改良型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  14,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Whitecrown_TrailCraft_Improved",
                                                      "INH_Gene_Skymark_WayfinderCraft_Improved"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_Irontree",
                          "name":  {
                                       "en":  "Irontree people",
                                       "ja":  "鉄樹の民"
                                   },
                          "description":  {
                                              "en":  "A basic inheritable type adapted to Irontree life and environment.",
                                              "ja":  "鉄樹の民の環境と暮らしに根ざした基礎遺伝子型。"
                                          },
                          "metabolism":  0,
                          "geneCount":  15,
                          "inheritable":  true,
                          "representativeGenes":  [
                                                      "INH_Gene_Irontree_BarkFrame_Base",
                                                      "INH_Gene_Irontree_NutrientCycle_Base",
                                                      "INH_Gene_Irontree_SporeSense_Base",
                                                      "INH_Gene_Irontree_CultivatorGrip_Base"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_Skymark",
                          "name":  {
                                       "en":  "Skymark people",
                                       "ja":  "空標の民"
                                   },
                          "description":  {
                                              "en":  "A basic inheritable type adapted to Skymark life and environment.",
                                              "ja":  "空標の民の環境と暮らしに根ざした基礎遺伝子型。"
                                          },
                          "metabolism":  0,
                          "geneCount":  16,
                          "inheritable":  true,
                          "representativeGenes":  [
                                                      "INH_Gene_Skymark_GliderFrame_Base",
                                                      "INH_Gene_Skymark_OxygenReserve_Base",
                                                      "INH_Gene_Skymark_HorizonVision_Base",
                                                      "INH_Gene_Skymark_ClimberGrip_Base"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_SphereArbiter",
                          "name":  {
                                       "en":  "Inheritance Sphere arbiter",
                                       "ja":  "継承圏調停官"
                                   },
                          "description":  {
                                              "en":  "An arbiter balancing traits from all six cultures.",
                                              "ja":  "六文化の資質を均衡させた改良型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  16,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Irontree_CompostCycle_Base",
                                                      "INH_Gene_Forge_HeatFocus_Base",
                                                      "INH_Gene_Whitecrown_TrailCraft_Base",
                                                      "INH_Gene_Tidering_ReefFrame_Base",
                                                      "INH_Gene_Skymark_AirflowCycle_Base",
                                                      "INH_Gene_Starmound_BastionFrame_Improved"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_Starmound",
                          "name":  {
                                       "en":  "Starmound people",
                                       "ja":  "星墓の民"
                                   },
                          "description":  {
                                              "en":  "A basic inheritable type adapted to Starmound life and environment.",
                                              "ja":  "星墓の民の環境と暮らしに根ざした基礎遺伝子型。"
                                          },
                          "metabolism":  0,
                          "geneCount":  15,
                          "inheritable":  true,
                          "representativeGenes":  [
                                                      "INH_Gene_Starmound_StrataFrame_Base",
                                                      "INH_Gene_Starmound_MineralReserve_Base",
                                                      "INH_Gene_Starmound_FaultHearing_Base",
                                                      "INH_Gene_Starmound_MasonryGrip_Base"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_ThermalColossus",
                          "name":  {
                                       "en":  "Thermal colossus",
                                       "ja":  "炉心重工体"
                                   },
                          "description":  {
                                              "en":  "A specialist for endurance and precise heavy work at the forge.",
                                              "ja":  "炉の持久力と精密な重作業に適した専門型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  17,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Forge_H7_ReserveCycle",
                                                      "INH_Gene_Forge_H7_EnduranceCycle",
                                                      "INH_Gene_Forge_H7_ExpeditionCraft",
                                                      "INH_Gene_Forge_H7_PrecisionControl"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_TideStrider",
                          "name":  {
                                       "en":  "Tide strider",
                                       "ja":  "潮環遠征歩兵"
                                   },
                          "description":  {
                                              "en":  "An expedition specialist with field adaptation and reserves.",
                                              "ja":  "潮環の野外適応と遠征備蓄を備えた専門型。"
                                          },
                          "metabolism":  -2,
                          "geneCount":  15,
                          "inheritable":  false,
                          "representativeGenes":  [
                                                      "INH_Gene_Tidering_H7_ReserveCycle",
                                                      "INH_Gene_Tidering_H7_ExpeditionReserve",
                                                      "INH_Gene_Tidering_H7_ExpeditionCraft",
                                                      "INH_Gene_Tidering_H7_FieldAdaptation"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_Tidering",
                          "name":  {
                                       "en":  "Tidering people",
                                       "ja":  "潮環の民"
                                   },
                          "description":  {
                                              "en":  "A basic inheritable type adapted to Tidering life and environment.",
                                              "ja":  "潮環の民の環境と暮らしに根ざした基礎遺伝子型。"
                                          },
                          "metabolism":  -1,
                          "geneCount":  16,
                          "inheritable":  true,
                          "representativeGenes":  [
                                                      "INH_Gene_Tidering_TideFrame_Base",
                                                      "INH_Gene_Tidering_WaterReserve_Base",
                                                      "INH_Gene_Tidering_CurrentSense_Base",
                                                      "INH_Gene_Tidering_SailorGrip_Base"
                                                  ]
                      },
                      {
                          "id":  "INH_Xeno_Whitecrown",
                          "name":  {
                                       "en":  "Whitecrown people",
                                       "ja":  "白冠の民"
                                   },
                          "description":  {
                                              "en":  "A basic inheritable type adapted to Whitecrown life and environment.",
                                              "ja":  "白冠の民の環境と暮らしに根ざした基礎遺伝子型。"
                                          },
                          "metabolism":  0,
                          "geneCount":  16,
                          "inheritable":  true,
                          "representativeGenes":  [
                                                      "INH_Gene_Whitecrown_SnowFrame_Base",
                                                      "INH_Gene_Whitecrown_WinterReserve_Base",
                                                      "INH_Gene_Whitecrown_DriftHearing_Base",
                                                      "INH_Gene_Whitecrown_SentinelGrip_Base"
                                                  ]
                      }
                  ],
    "diplomacy":  {
                      "compatibility":  {
                                            "status":  "unverified",
                                            "note":  {
                                                         "en":  "Compatibility between cultures remains unverified.",
                                                         "ja":  "文化間の相性は確認中です。"
                                                     },
                                            "pairs":  [

                                                      ]
                                        },
                      "tradeDividend":  {
                                            "specialtyItemsPerCulture":  1,
                                            "cooldownDays":  10,
                                            "silverPerCulture":  140
                                        },
                      "treaties":  [
                                       {
                                           "id":  "trade",
                                           "name":  {
                                                        "en":  "Trade Compact",
                                                        "ja":  "通商条約"
                                                    },
                                           "goodwill":  25,
                                           "relationGain":  5,
                                           "feeSilver":  120,
                                           "effect":  {
                                                          "en":  "One specialty item and 120 silver",
                                                          "ja":  "特産品1個とシルバー120"
                                                      }
                                       },
                                       {
                                           "id":  "fellowship",
                                           "name":  {
                                                        "en":  "Cultural Fellowship",
                                                        "ja":  "文化交流協定"
                                                    },
                                           "goodwill":  40,
                                           "relationGain":  8,
                                           "feeSilver":  150,
                                           "effect":  {
                                                          "en":  "A colonist thought",
                                                          "ja":  "入植者に思い出"
                                                      }
                                       },
                                       {
                                           "id":  "defense",
                                           "name":  {
                                                        "en":  "Mutual Defense Pact",
                                                        "ja":  "相互防衛条約"
                                                    },
                                           "goodwill":  60,
                                           "relationGain":  10,
                                           "feeSilver":  220,
                                           "effect":  {
                                                          "en":  "40 steel",
                                                          "ja":  "スチール40"
                                                      }
                                       }
                                   ]
                  },
    "sources":  [
                    "Docs/PlayerGuide/02_SixCulturesAndDiplomacyGuide_JA.md",
                    "Docs/PlayerGuide/02_SixCulturesAndDiplomacyGuide_EN.md",
                    "work/staging-mods-175036/Metabolism.md",
                    "work/staging-mods-175036/Inheritance.Core/Defs/Inheritance_17/Xenotypes_16.xml",
                    "work/staging-mods-175036/Inheritance.Core/Languages/Japanese/Keyed/INH_Xenotypes_Keys.xml"
                ],
    "metabolismNote":  {
                           "en":  "Calculated from staged definitions; additional patches and activation in game are not verified.",
                           "ja":  "ステージ済み定義の集計。追加パッチや実ゲームでの有効化は未検証。"
                       }
};
