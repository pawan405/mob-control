# Playtest checklist

Use this checklist when validating a level in the Editor or on Android.

## Movement and gates

- Start the level and steer to both road edges.
- Cross each paired gate once. Verify the trailing crowd does not apply the other offer.
- Compare the visible crowd with the HUD count after adding and losing runners.

## Encounters and progression

- Check that moving traps hit only when their damage colliders overlap runners.
- At the final encounter, verify the crowd stops and the boss or bunch resolves.
- Verify the completion panel opens and Next Level loads the expected scene.
- Complete a fifth regular level and verify the bonus transition.
- Complete level 12 and verify the next regular level uses a generated variation.

## Device checks

- Repeat touch steering and scene transitions on an Android device.
- Review the Console or device logs for errors during loading and completion.
