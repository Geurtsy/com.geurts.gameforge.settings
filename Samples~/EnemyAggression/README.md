# Enemy Aggression demonstration

This is an optional example of game-owned behavior reading the reusable applied-value receiver. It does not define or change the consuming game's enemy design.

Create a Float definition with ID `game.enemy.aggression`, owner `game.enemy`, range 0–3, default 1 and adapter `game.appliedValue`. Reference it in a Resources SettingsCatalogue. On a new demonstration object, add SettingsAppliedValue and assign the definition. Add SettingsProviderHost and reference that receiver in Sources. Add EnemyAggressionDemo, assign the receiver and a separate demonstration target.

Connect the same definition to a generated Settings screen or an ordered Setting control in UI Foundations. Stage, Apply, Cancel and Reset use the normal Settings transaction. The sample moves its own object only while the receiver has activated, using aggression for its detection radius and movement speed. It never writes settings, captures defaults or registers another provider itself.

Use an isolated test scene and the Editor's separate Library data path. Importing this sample adds source files only; it does not create scene objects or modify an existing menu.
