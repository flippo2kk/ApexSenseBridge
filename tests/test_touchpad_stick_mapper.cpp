#ifdef NDEBUG
#undef NDEBUG
#endif

#include "dualsense/TouchpadStickMapper.h"
#include "flydigi/Apex6Imu.h"

#include <cassert>
#include <cstdint>

using namespace asb::dualsense;
namespace apex6 = asb::flydigi::apex6;

namespace {

DualSenseInputState sticks(int lx, int ly, int rx, int ry) {
    DualSenseInputState state;
    state.lx = static_cast<std::uint8_t>(lx);
    state.ly = static_cast<std::uint8_t>(ly);
    state.rx = static_cast<std::uint8_t>(rx);
    state.ry = static_cast<std::uint8_t>(ry);
    return state;
}

} // namespace

int main() {
    // Mode names used by the CLI, Tray setting and telemetry.
    assert(parseTouchpadStickMode("off") == TouchpadStickMode::Off);
    assert(parseTouchpadStickMode("CENTER") == TouchpadStickMode::Center);
    assert(parseTouchpadStickMode("split") == TouchpadStickMode::Split);
    assert(parseTouchpadStickMode("sides") == TouchpadStickMode::Split);
    assert(!parseTouchpadStickMode("both"));
    assert(!parseTouchpadStickMode(""));
    assert(touchpadStickModeName(TouchpadStickMode::Off) == "off");
    assert(touchpadStickModeName(TouchpadStickMode::Center) == "center");
    assert(touchpadStickModeName(TouchpadStickMode::Split) == "split");

    // Two activation modes: Hold (legacy) and Toggle (press to switch).
    assert(parseTouchpadStickActivation("hold") == TouchpadStickActivation::Hold);
    assert(parseTouchpadStickActivation("HELD") == TouchpadStickActivation::Hold);
    assert(parseTouchpadStickActivation("toggle") == TouchpadStickActivation::Toggle);
    assert(parseTouchpadStickActivation("TOGGLE") == TouchpadStickActivation::Toggle);
    assert(parseTouchpadStickActivation("press") == TouchpadStickActivation::Toggle);
    assert(parseTouchpadStickActivation("tap") == TouchpadStickActivation::Toggle);
    assert(!parseTouchpadStickActivation("auto"));
    assert(!parseTouchpadStickActivation(""));
    assert(touchpadStickActivationName(TouchpadStickActivation::Hold) == "hold");
    assert(touchpadStickActivationName(TouchpadStickActivation::Toggle) == "toggle");

    // Modifier-button selection: one button, several buttons, all, none.
    {
        assert(parseTouchpadStickButtons("LM") == kTouchpadStickButtonLM);
        assert(parseTouchpadStickButtons("m1") == kTouchpadStickButtonM1);
        assert(parseTouchpadStickButtons("LM,RM") ==
               (kTouchpadStickButtonLM | kTouchpadStickButtonRM));
        assert(parseTouchpadStickButtons("m4, Turbo; fn+rm") ==
               (kTouchpadStickButtonM4 | kTouchpadStickButtonTurbo |
                kTouchpadStickButtonFn | kTouchpadStickButtonRM));
        assert(parseTouchpadStickButtons("all") == kAllTouchpadStickButtons);
        assert(parseTouchpadStickButtons("ALL") == kAllTouchpadStickButtons);
        assert(parseTouchpadStickButtons("none") == 0);
        assert(parseTouchpadStickButtons("none") == std::uint16_t{0});
        assert(!parseTouchpadStickButtons(""));
        assert(!parseTouchpadStickButtons("LM,UNKNOWN"));
        assert(!parseTouchpadStickButtons(",,"));
        assert(formatTouchpadStickButtons(0) == "none");
        assert(formatTouchpadStickButtons(kTouchpadStickButtonLM) == "LM");
        assert(formatTouchpadStickButtons(kTouchpadStickButtonM4 |
                                          kTouchpadStickButtonLM) == "M4,LM");
        assert(formatTouchpadStickButtons(kAllTouchpadStickButtons) ==
               "M1,M2,M3,M4,LM,RM,FN,TURBO");
        for (std::uint8_t raw = 0; raw < 4; ++raw) {
            assert(touchpadStickButtonsFromRaw(raw, 0) == 0);
        }
        assert(touchpadStickButtonsFromRaw(
                   apex6::kOperatorExtraM1 | apex6::kOperatorExtraM4 |
                       apex6::kOperatorExtraLM | apex6::kOperatorExtraRM,
                   apex6::kOperatorSystemFn) ==
               (kTouchpadStickButtonM1 | kTouchpadStickButtonM4 |
                kTouchpadStickButtonLM | kTouchpadStickButtonRM |
                kTouchpadStickButtonFn));
        assert(touchpadStickButtonsFromRaw(
                   0xFF, apex6::kOperatorSystemFn | apex6::kOperatorSystemTurbo) ==
               kAllTouchpadStickButtons);
        // TouchpadStickButtonsFromRaw ignores the Guide bit and other system bits.
        assert(touchpadStickButtonsFromRaw(0x03, 0x0C) == 0);

        // Regression: the available-stream wrapper used `stream && mask`,
        // which collapsed every non-zero button mask to the boolean 1 and so
        // made LM/RM/M2-M4/TURBO look like M1 to the selection filter.
        assert(touchpadStickButtonMaskOrNone(true, 0x10) ==
               kTouchpadStickButtonLM);
        assert(touchpadStickButtonMaskOrNone(true, 0x80) ==
               kTouchpadStickButtonTurbo);
        assert(touchpadStickButtonMaskOrNone(true, kAllTouchpadStickButtons) ==
               kAllTouchpadStickButtons);
        assert(touchpadStickButtonMaskOrNone(false, 0x10) == 0);
        assert(touchpadStickButtonMaskOrNone(true, 0) == 0);
    }

    // Off never touches the touchpad.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Off);
        auto state = sticks(255, 128, 0, 128);
        assert(!mapper.apply(state, true));
        assert(!state.touch1Active && !state.touch2Active);
        assert(!mapper.touchActive());
    }

    // Center: two independent touch points, both start at the centre and each
    // stick can travel over the whole pad. Both sticks work at the same time.
    {
        TouchpadStickMapper mapper;
        auto state = sticks(128, 128, 128, 128);
        assert(!mapper.apply(state, true)); // held modifier alone: no tap
        assert(!state.touch1Active && !state.touch2Active);

        state = sticks(255, 128, 128, 128);
        assert(mapper.apply(state, true)); // left stick: touch-down at the centre
        assert(state.touch1Active && state.touch1X == 960 && state.touch1Y == 540);
        assert(!state.touch2Active);
        assert(mapper.apply(state, true)); // next report follows the stick
        assert(state.touch1Active && state.touch1X == 1840 && state.touch1Y == 540);
        assert(!state.touch2Active);
        assert(mapper.stats().touch1Activations == 1);

        // Right stick is an independent second touch point from the centre.
        state = sticks(128, 128, 128, 0);
        assert(mapper.apply(state, true));
        assert(!state.touch1Active);
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 540);
        assert(mapper.apply(state, true));
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 160);
        assert(mapper.stats().touch2Activations == 1);

        // Returning to centre lifts the active contacts.
        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true); // returning to centre lifts the active contacts
        assert(!state.touch1Active && !state.touch2Active);

        // Both sticks spread outward simultaneously give two independent
        // contacts: left stick left -> touch 1 to the left edge, right stick
        // right -> touch 2 to the right edge.
        state = sticks(0, 128, 255, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 540);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 80 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 1840 && state.touch2Y == 540);
        assert(mapper.stats().touch1Activations == 2);
        assert(mapper.stats().touch2Activations == 2);

        // Modifier release clears both contacts; subsequent idle calls leave a
        // touch generated by another mapper untouched.
        state = sticks(255, 128, 128, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active);
        assert(mapper.apply(state, false));
        assert(!state.touch1Active && !state.touch2Active);
        DualSenseInputState gesture;
        gesture.touch1Active = true;
        gesture.touch1X = 320;
        gesture.touch1Y = 540;
        assert(!mapper.apply(gesture, false));
        assert(gesture.touch1Active && gesture.touch1X == 320);
    }

    // Deadzone, jitter tolerance and outward-only strokes: small noise does not
    // touch, a tiny inward wobble (< 3% of full travel) keeps the finger down,
    // but as soon as the stick starts returning toward the centre (>= 3% drop
    // from the peak) the contact is lifted. The stick must then return to the
    // centre before another outward stroke can touch again.
    {
        TouchpadStickMapper mapper;
        auto state = sticks(128 + 20, 128, 128, 128); // ~0.157: below engage
        assert(!mapper.apply(state, true));
        assert(!state.touch1Active);
        state = sticks(128 + 30, 128, 128, 128); // ~0.236: touch-down at anchor
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 960);
        state = sticks(128 + 28, 128, 128, 128); // ~0.22: jitter, still active
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X > 960);
        state = sticks(128 + 60, 128, 128, 128); // ~0.47: moving outward
        assert(mapper.apply(state, true));
        assert(state.touch1Active);
        state = sticks(128 + 58, 128, 128, 128); // ~0.46: tiny wobble at peak
        assert(mapper.apply(state, true));
        assert(state.touch1Active); // 1.6% wobble is jitter, not a return
        state = sticks(128 + 40, 128, 128, 128); // ~0.31: starts returning
        mapper.apply(state, true);
        assert(!state.touch1Active); // finger lifted, no inward drag
        assert(mapper.stats().touch1Activations == 1);
        // Pushing outward again is ignored until the stick was back at centre.
        state = sticks(128 + 80, 128, 128, 128);
        assert(!mapper.apply(state, true));
        assert(!state.touch1Active);
        state = sticks(128 + 100, 128, 128, 128);
        assert(!mapper.apply(state, true));
        assert(!state.touch1Active);
        state = sticks(128 + 4, 128, 128, 128); // near centre: re-arms
        mapper.apply(state, true);
        assert(!state.touch1Active);
        state = sticks(128 + 40, 128, 128, 128); // new outward stroke
        assert(mapper.apply(state, true));
        assert(state.touch1Active);
        state = sticks(128 + 80, 128, 128, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active);
        assert(mapper.stats().touch1Activations == 2);
    }

    // Two-finger GTA 6 map pinch-out (zoom in): both sticks spread outward
    // (left stick left, right stick right) -> two contacts start at the centre
    // and move outward; pulling either stick back lifts only that finger;
    // pushing it outward again without centering does nothing; after centering
    // a fresh touch works while the other finger may stay down.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(128, 128, 128, 128);
        assert(!mapper.apply(state, true));
        state = sticks(0, 128, 255, 128); // both spread outward from centre
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 540);
        state = sticks(0, 128, 255, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 80);
        assert(state.touch2Active && state.touch2X == 1840);
        // Right stick starts returning: right finger lifted; left still down.
        state = sticks(0, 128, 128 + 60, 128); // right magnitude ~0.47 (peak 1.0)
        mapper.apply(state, true);
        assert(state.touch1Active && state.touch1X == 80);
        assert(!state.touch2Active);
        // Right pushed outward again without centering: no new finger.
        state = sticks(0, 128, 255, 128);
        mapper.apply(state, true);
        assert(state.touch1Active && state.touch1X == 80);
        assert(!state.touch2Active);
        assert(mapper.stats().touch2Activations == 1);
        // Right returns to centre; left remains active.
        state = sticks(0, 128, 128, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 80 && !state.touch2Active);
        state = sticks(0, 128, 255, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch2Active && state.touch2X == 960);
        assert(mapper.stats().touch2Activations == 2);
        // Now left returns first: only the left finger lifts.
        state = sticks(128 + 60, 128, 255, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active);
        assert(state.touch2Active && state.touch2X == 1840);
        assert(mapper.stats().touch1Activations == 1);
    }

    // Inward pinch (zoom out): both sticks are pushed toward each other (left
    // stick right, right stick left). The two contacts start at the outer edges
    // of the pad and converge to the centre as the sticks converge; returning
    // the sticks toward neutral lifts both and requires them to be centred
    // before another touch can start.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(128 + 30, 128, 128 - 30, 128); // both inward ~0.236
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 80 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 1840 && state.touch2Y == 540);
        assert(mapper.stats().touch1Activations == 1);
        assert(mapper.stats().touch2Activations == 1);

        // Pushing both sticks further toward each other moves the contacts
        // inward from the edges toward the centre, symmetrically.
        state = sticks(128 + 70, 128, 128 - 70, 128); // ~0.55 inward
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch2Active);
        const auto inwardLeftX = state.touch1X;
        const auto inwardRightX = state.touch2X;
        assert(inwardLeftX > 80 && inwardLeftX < 960);
        assert(inwardRightX > 960 && inwardRightX < 1840);
        assert(inwardLeftX + inwardRightX >= 1919 && inwardLeftX + inwardRightX <= 1921);
        assert(state.touch1Y == 540 && state.touch2Y == 540);

        // Full inward deflection: both fingers meet at the centre.
        state = sticks(255, 128, 0, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch2Active);
        assert(state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2X == 960 && state.touch2Y == 540);
        assert(mapper.stats().touch1Activations == 1);
        assert(mapper.stats().touch2Activations == 1);

        // Starting to move back toward neutral lifts both contacts; pushing
        // inward again without centring does nothing, and returning to centre
        // re-arms a fresh pinch that again starts at the outer edges.
        state = sticks(128 + 70, 128, 128 - 70, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);
        state = sticks(128 + 30, 128, 128 - 30, 128);
        assert(!mapper.apply(state, true));
        assert(!state.touch1Active && !state.touch2Active);
        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);
        state = sticks(128 + 30, 128, 128 - 30, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 80);
        assert(state.touch2Active && state.touch2X == 1840);
        assert(mapper.stats().touch1Activations == 2);
        assert(mapper.stats().touch2Activations == 2);
    }

    // Angled inward pinch: the contacts may converge at any angle, not only
    // horizontally. Each contact starts on the pad boundary opposite its own
    // stick tilt and travels straight toward the centre.
    {
        // Diagonal pinch: left stick up-right, right stick down-left. Touch 1
        // starts at the bottom-left corner area (580,920), touch 2 at the
        // top-right corner area (1340,160); both travel diagonally inward.
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(128 + 60, 128 - 60, 128 - 60, 128 + 60);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 580 && state.touch1Y == 920);
        assert(state.touch2Active && state.touch2X == 1340 && state.touch2Y == 160);
        state = sticks(128 + 60, 128 - 60, 128 - 60, 128 + 60);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch2Active);
        assert(state.touch1X > 580 && state.touch1X < 960);
        assert(state.touch1Y > 540 && state.touch1Y < 920);
        assert(state.touch2X > 960 && state.touch2X < 1340);
        assert(state.touch2Y > 160 && state.touch2Y < 540);
        assert(state.touch1X + state.touch2X >= 1919 && state.touch1X + state.touch2X <= 1921);
        assert(state.touch1Y + state.touch2Y >= 1079 && state.touch1Y + state.touch2Y <= 1081);
        // Full diagonal deflection: both contacts meet at the centre.
        state = sticks(255, 0, 0, 255); // left up-right, right down-left
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch2Active);
        assert(state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2X == 960 && state.touch2Y == 540);
        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);
    }
    {
        // Both sticks tilted up and toward each other: both contacts start on
        // the BOTTOM edge (left/right of centre) and converge upward to the
        // centre; full deflection once again ends at (960,540).
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(255, 0, 0, 0); // left up-right, right up-left
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch2Active);
        assert(state.touch1Y == 920 && state.touch2Y == 920);
        assert(state.touch1X >= 560 && state.touch1X <= 610);
        assert(state.touch2X >= 1310 && state.touch2X <= 1370);
        state = sticks(255, 0, 0, 0);
        assert(mapper.apply(state, true));
        assert(state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2X == 960 && state.touch2Y == 540);
    }
    {
        // Both sticks tilted down and toward each other: both contacts start
        // on the TOP edge and converge downward to the centre.
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(255, 255, 0, 255); // left down-right, right down-left
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch2Active);
        assert(state.touch1Y == 160 && state.touch2Y == 160);
        assert(state.touch1X >= 560 && state.touch1X <= 610);
        assert(state.touch2X >= 1310 && state.touch2X <= 1370);
        state = sticks(255, 255, 0, 255);
        assert(mapper.apply(state, true));
        assert(state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2X == 960 && state.touch2Y == 540);
    }

    // Hold vs Toggle activation. Toggle arms the touchpad with a fresh press of
    // the selected modifier button and keeps it armed after release; another
    // fresh press switches it off and clears any contact.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Center, TouchpadStickActivation::Toggle);
        assert(mapper.activation() == TouchpadStickActivation::Toggle);
        auto center = sticks(128, 128, 128, 128);
        assert(!mapper.apply(center, true)); // press while centred: arm only
        assert(!center.touch1Active);
        center = sticks(128, 128, 128, 128);
        assert(!mapper.apply(center, false)); // release: stays armed
        assert(mapper.modifierHeld());
        auto state = sticks(255, 128, 128, 128);
        assert(mapper.apply(state, false)); // stick outward while button released
        assert(state.touch1Active && state.touch1X == 960);
        assert(mapper.apply(state, false));
        assert(state.touch1Active && state.touch1X == 1840);
        // Inward return still lifts the finger and requires centre.
        state = sticks(128 + 60, 128, 128, 128);
        mapper.apply(state, false);
        assert(!state.touch1Active);
        state = sticks(255, 128, 128, 128); // blocked until centred
        mapper.apply(state, false);
        assert(!state.touch1Active);
        state = sticks(128, 128, 128, 128);
        mapper.apply(state, false);
        state = sticks(255, 128, 128, 128);
        assert(mapper.apply(state, false));
        assert(state.touch1Active);
        // Fresh press toggles the touchpad off and clears the active contact.
        state = sticks(255, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active);
        assert(!mapper.modifierHeld());
        // While toggled off, releasing and deflecting the stick does nothing.
        state = sticks(255, 128, 128, 128);
        assert(!mapper.apply(state, false));
        assert(!state.touch1Active);
        // Second fresh press toggles on again; holding it does not auto-repeat.
        center = sticks(128, 128, 128, 128);
        mapper.apply(center, true);
        center = sticks(128, 128, 128, 128);
        mapper.apply(center, true);
        assert(mapper.modifierHeld());
        state = sticks(255, 128, 128, 128);
        assert(mapper.apply(state, false));
        assert(state.touch1Active);
        // Switching to Hold disarms until a selected button is actually held.
        mapper.setActivation(TouchpadStickActivation::Hold);
        state = sticks(255, 128, 128, 128);
        assert(!mapper.apply(state, false));
        assert(!state.touch1Active);
        state = sticks(255, 128, 128, 128);
        assert(mapper.apply(state, true));
        assert(state.touch1Active);
    }

    // Split: left stick = touch 1 in the left half, right stick = touch 2 in
    // the right half. Either stick can be used alone; both give two contacts.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Split);
        auto state = sticks(128, 128, 128, 128);
        assert(!mapper.apply(state, true));
        assert(!state.touch1Active && !state.touch2Active);

        state = sticks(255, 128, 128, 128);
        assert(mapper.apply(state, true)); // anchor left centre
        assert(state.touch1Active && state.touch1X == 480 && state.touch1Y == 540);
        assert(!state.touch2Active);
        assert(mapper.apply(state, true)); // follow right, stays in left half
        assert(state.touch1Active && state.touch1X == 900 && state.touch1Y == 540);
        assert(!state.touch2Active);

        state = sticks(128, 128, 255, 128);
        assert(mapper.apply(state, true)); // only right stick: anchor right centre
        assert(!state.touch1Active);
        assert(state.touch2Active && state.touch2X == 1440 && state.touch2Y == 540);
        assert(mapper.apply(state, true));
        assert(state.touch2Active && state.touch2X == 1860 && state.touch2Y == 540);

        state = sticks(0, 128, 128, 0); // left stick left + right stick up
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 480 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 1440 && state.touch2Y == 160);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 60 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 1440 && state.touch2Y == 160);
        assert(mapper.stats().touch1Activations >= 2);
        assert(mapper.stats().touch2Activations == 1);
        assert(mapper.apply(state, false));
        assert(!state.touch1Active && !state.touch2Active);
    }

    // Corner deflection stays inside the 1920x943 touchpad.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(255, 0, 128, 128);
        assert(mapper.apply(state, true));
        assert(mapper.apply(state, true));
        assert(state.touch1Active);
        assert(state.touch1X <= 1919 && state.touch1Y <= 942);
        assert(state.touch1X >= 960 && state.touch1Y <= 540);
    }

    // Switching modes clears the previous mode's state.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(255, 128, 255, 128);
        assert(mapper.apply(state, true));
        mapper.setMode(TouchpadStickMode::Split);
        assert(mapper.apply(state, true));
        assert(state.touch1Active && state.touch1X == 480);
        assert(state.touch2Active && state.touch2X == 1440);
        mapper.reset();
        assert(!mapper.modifierHeld() && !mapper.touchActive());
    }

    // Pressing L3/R3 while a modifier is held also presses the touchpad.
    // L3 anchors/touches the left contact at the centre; R3 does the same for
    // the right contact; both sticks can be clicked at once.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(128, 128, 128, 128);
        state.buttons = button::kL3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kL3) != 0);
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 960 && state.touch1Y == 540);
        assert(!state.touch2Active);
        assert(mapper.stats().touchpadClicks == 1);

        state = sticks(128, 128, 128, 128);
        state.buttons = button::kL3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 960);
        assert(mapper.stats().touchpadClicks == 1); // still one press

        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert((state.buttons & button::kTouchpadClick) == 0);
        assert(!state.touch1Active && !state.touch2Active);

        // R3 anchors touch 2 at the centre while the left stick drives touch 1.
        state = sticks(255, 128, 128, 128);
        state.buttons = button::kR3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 540);
        state = sticks(255, 128, 128, 128);
        state.buttons = button::kR3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 1840);
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 540);
        assert(mapper.stats().touchpadClicks == 2);

        // Returning the left stick to centre lifts only touch 1; R3 keeps the
        // right contact alive at its anchor.
        state = sticks(128, 128, 128, 128);
        state.buttons = button::kR3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(!state.touch1Active);
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 540);

        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);
        assert((state.buttons & button::kTouchpadClick) == 0);

        // Both stick clicks at once give both contacts at the centre and one
        // touchpad click.
        state = sticks(128, 128, 128, 128);
        state.buttons = button::kL3 | button::kR3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 960 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 960 && state.touch2Y == 540);
        assert(mapper.stats().touchpadClicks == 3);

        // Lift both contacts before checking an unrelated gesture touch.
        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);

        // Without the modifier, pressing a stick never presses the touchpad and
        // does not disturb an existing gesture touch.
        DualSenseInputState gesture = sticks(128, 128, 128, 128);
        gesture.buttons = button::kL3 | button::kR3;
        gesture.touch1Active = true;
        gesture.touch1X = 320;
        gesture.touch1Y = 540;
        assert(!mapper.apply(gesture, false));
        assert((gesture.buttons & button::kTouchpadClick) == 0);
        assert(gesture.touch1Active && gesture.touch1X == 320);
        assert(mapper.stats().touchpadClicks == 3);
    }

    // Split mode: L3 anchors the left contact, R3 anchors the right contact;
    // both sticks can be clicked at once, and a click can be combined with a
    // deflected stick on the other side.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Split);
        auto state = sticks(128, 128, 128, 128);
        state.buttons = button::kL3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 480 && state.touch1Y == 540);
        assert(!state.touch2Active);

        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);
        assert((state.buttons & button::kTouchpadClick) == 0);

        state = sticks(128, 128, 128, 128);
        state.buttons = button::kR3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(!state.touch1Active);
        assert(state.touch2Active && state.touch2X == 1440 && state.touch2Y == 540);

        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);
        assert((state.buttons & button::kTouchpadClick) == 0);

        state = sticks(128, 128, 128, 128);
        state.buttons = button::kL3 | button::kR3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 480 && state.touch1Y == 540);
        assert(state.touch2Active && state.touch2X == 1440 && state.touch2Y == 540);

        state = sticks(255, 128, 128, 128); // left stick right, R3 held
        state.buttons = button::kR3;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active && state.touch1X == 900);
        assert(state.touch2Active && state.touch2X == 1440 && state.touch2Y == 540);

        state = sticks(128, 128, 128, 128);
        mapper.apply(state, true);
        assert(!state.touch1Active && !state.touch2Active);
        assert((state.buttons & button::kTouchpadClick) == 0);
        assert(mapper.stats().touchpadClicks == 3);
    }

    // While the touchpad modifier is held the same stick must not reach the
    // game as camera movement or an L3/R3 press. BridgeCommand calls
    // suppressStickInput after mapping; other buttons and touch data stay.
    {
        TouchpadStickMapper mapper(TouchpadStickMode::Center);
        auto state = sticks(255, 0, 0, 255);
        state.buttons = button::kL3 | button::kR3 | button::kSquare |
                        button::kOptions;
        assert(mapper.apply(state, true));
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active);
        suppressStickInput(state);
        assert(state.lx == 0x80 && state.ly == 0x80 &&
               state.rx == 0x80 && state.ry == 0x80);
        assert((state.buttons & (button::kL3 | button::kR3)) == 0);
        assert((state.buttons & button::kSquare) != 0);
        assert((state.buttons & button::kOptions) != 0);
        assert((state.buttons & button::kTouchpadClick) != 0);
        assert(state.touch1Active);

        // Without a modifier the helper is not called, so the raw stick and
        // L3/R3 remain visible to the game.
        auto normal = sticks(255, 0, 0, 255);
        normal.buttons = button::kL3 | button::kR3 | button::kSquare;
        mapper.apply(normal, false);
        assert(normal.lx == 255 && normal.ly == 0 &&
               normal.rx == 0 && normal.ry == 255);
        assert((normal.buttons & (button::kL3 | button::kR3)) ==
               (button::kL3 | button::kR3));
    }
    return 0;
}
