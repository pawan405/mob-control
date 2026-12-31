# Procedural levels

After the authored campaign, `LevelCampaign.SceneFor` rotates whole scene themes. `ProceduralDungeon` uses the level number as a seed to vary gate offers, optional rows and some bombs. Flat bridge scenes can also shift whole gate rows.

`ProceduralScenery` uses the content catalog to replace eligible scenery within a theme. `ProceduralBossEncounter` attempts to replace the final bunch with a boss. The original scene remains the base for each variation.
