#include "dualsense/TouchpadStickMapper.h"

#include "flydigi/Apex6Imu.h"

#include <algorithm>
#include <array>
#include <cmath>

namespace asb::dualsense {

namespace {

constexpr bool equalsIgnoreCase(std::string_view left,
                                std::string_view right) noexcept {
    if (left.size() != right.size()) return false;
    for (std::size_t index = 0; index < left.size(); ++index) {
        const auto lower = [](char c) noexcept {
            return c >= 'A' && c <= 'Z' ? static_cast<char>(c - 'A' + 'a') : c;
        };
        if (lower(left[index]) != lower(right[index])) return false;
    }
    return true;
}

struct ButtonName {
    std::uint16_t bit;
    std::string_view name;
};

constexpr std::array<ButtonName, kTouchpadStickButtonCount> kButtonNames{{
    {kTouchpadStickButtonM1, "M1"},
    {kTouchpadStickButtonM2, "M2"},
    {kTouchpadStickButtonM3, "M3"},
    {kTouchpadStickButtonM4, "M4"},
    {kTouchpadStickButtonLM, "LM"},
    {kTouchpadStickButtonRM, "RM"},
    {kTouchpadStickButtonFn, "FN"},
    {kTouchpadStickButtonTurbo, "TURBO"},
}};

constexpr std::string_view trimView(std::string_view value) noexcept {
    while (!value.empty() &&
           (value.front() == ' ' || value.front() == '\t' ||
            value.front() == '\r' || value.front() == '\n')) {
        value.remove_prefix(1);
    }
    while (!value.empty() &&
           (value.back() == ' ' || value.back() == '\t' ||
            value.back() == '\r' || value.back() == '\n')) {
        value.remove_suffix(1);
    }
    return value;
}

constexpr bool isButtonDelimiter(char value) noexcept {
    return value == ',' || value == ';' || value == ' ' || value == '\t' ||
           value == '\r' || value == '\n' || value == '+' || value == '|';
}

} // namespace

std::optional<TouchpadStickMode> parseTouchpadStickMode(
    std::string_view name) noexcept {
    if (equalsIgnoreCase(name, "off")) return TouchpadStickMode::Off;
    if (equalsIgnoreCase(name, "center")) return TouchpadStickMode::Center;
    if (equalsIgnoreCase(name, "split") || equalsIgnoreCase(name, "sides")) {
        return TouchpadStickMode::Split;
    }
    return std::nullopt;
}

std::string_view touchpadStickModeName(TouchpadStickMode mode) noexcept {
    switch (mode) {
    case TouchpadStickMode::Off: return "off";
    case TouchpadStickMode::Center: return "center";
    case TouchpadStickMode::Split: return "split";
    }
    return "center";
}

std::optional<TouchpadStickActivation> parseTouchpadStickActivation(
    std::string_view name) noexcept {
    if (equalsIgnoreCase(name, "hold") || equalsIgnoreCase(name, "held") ||
        equalsIgnoreCase(name, "while-held")) {
        return TouchpadStickActivation::Hold;
    }
    if (equalsIgnoreCase(name, "toggle") || equalsIgnoreCase(name, "press") ||
        equalsIgnoreCase(name, "tap") || equalsIgnoreCase(name, "click") ||
        equalsIgnoreCase(name, "switch")) {
        return TouchpadStickActivation::Toggle;
    }
    return std::nullopt;
}

std::string_view touchpadStickActivationName(
    TouchpadStickActivation activation) noexcept {
    switch (activation) {
    case TouchpadStickActivation::Hold: return "hold";
    case TouchpadStickActivation::Toggle: return "toggle";
    }
    return "hold";
}

std::optional<std::uint16_t> parseTouchpadStickButtons(
    std::string_view spec) noexcept {
    spec = trimView(spec);
    if (spec.empty()) return std::nullopt;
    if (equalsIgnoreCase(spec, "all")) return kAllTouchpadStickButtons;
    if (equalsIgnoreCase(spec, "none")) return std::uint16_t{0};

    std::uint16_t mask = 0;
    bool any = false;
    std::size_t position = 0;
    while (position < spec.size()) {
        while (position < spec.size() && isButtonDelimiter(spec[position])) {
            ++position;
        }
        const std::size_t start = position;
        while (position < spec.size() && !isButtonDelimiter(spec[position])) {
            ++position;
        }
        const auto token = spec.substr(start, position - start);
        if (token.empty()) continue;
        any = true;
        bool found = false;
        for (const auto& entry : kButtonNames) {
            if (equalsIgnoreCase(token, entry.name)) {
                mask |= entry.bit;
                found = true;
                break;
            }
        }
        if (!found) return std::nullopt;
    }
    if (!any) return std::nullopt;
    return mask;
}

std::string formatTouchpadStickButtons(std::uint16_t mask) {
    if (mask == 0) return "none";
    std::string result;
    for (const auto& entry : kButtonNames) {
        if ((mask & entry.bit) == 0) continue;
        if (!result.empty()) result.push_back(',');
        result.append(entry.name);
    }
    return result.empty() ? std::string("none") : result;
}

std::uint16_t touchpadStickButtonsFromRaw(
    std::uint8_t extraButtons, std::uint8_t systemButtons) noexcept {
    std::uint16_t mask = 0;
    if ((extraButtons & asb::flydigi::apex6::kOperatorExtraM1) != 0) mask |= kTouchpadStickButtonM1;
    if ((extraButtons & asb::flydigi::apex6::kOperatorExtraM2) != 0) mask |= kTouchpadStickButtonM2;
    if ((extraButtons & asb::flydigi::apex6::kOperatorExtraM3) != 0) mask |= kTouchpadStickButtonM3;
    if ((extraButtons & asb::flydigi::apex6::kOperatorExtraM4) != 0) mask |= kTouchpadStickButtonM4;
    if ((extraButtons & asb::flydigi::apex6::kOperatorExtraLM) != 0) mask |= kTouchpadStickButtonLM;
    if ((extraButtons & asb::flydigi::apex6::kOperatorExtraRM) != 0) mask |= kTouchpadStickButtonRM;
    if ((systemButtons & asb::flydigi::apex6::kOperatorSystemFn) != 0) mask |= kTouchpadStickButtonFn;
    if ((systemButtons & asb::flydigi::apex6::kOperatorSystemTurbo) != 0) mask |= kTouchpadStickButtonTurbo;
    return mask;
}

void suppressStickInput(DualSenseInputState& state) noexcept {
    state.lx = 0x80;
    state.ly = 0x80;
    state.rx = 0x80;
    state.ry = 0x80;
    state.buttons = static_cast<std::uint16_t>(
        state.buttons & ~static_cast<std::uint16_t>(button::kL3 | button::kR3));
}

TouchpadStickMapper::TouchpadStickMapper(
    TouchpadStickMode mode, TouchpadStickActivation activation) noexcept
    : mode_(mode), activation_(activation) {}

void TouchpadStickMapper::setMode(TouchpadStickMode mode) noexcept {
    mode_ = mode;
    reset();
}

void TouchpadStickMapper::setActivation(TouchpadStickActivation activation) noexcept {
    if (activation_ == activation) return;
    activation_ = activation;
    reset();
}

void TouchpadStickMapper::reset() noexcept {
    leftTouch_ = TouchState{};
    rightTouch_ = TouchState{};
    pinchInPair_ = false;
    modifierHeld_ = false;
    modifierPressedPrev_ = false;
    toggleArmed_ = false;
    applying_ = false;
    clickHeldPrev_ = false;
}

TouchpadStickMapper::StickVector TouchpadStickMapper::readStick(
    std::uint8_t x, std::uint8_t y) noexcept {
    double nx = (static_cast<int>(x) - 128) / 127.0;
    double ny = (128 - static_cast<int>(y)) / 127.0;
    double magnitude = std::hypot(nx, ny);
    if (magnitude > 1.0) {
        nx /= magnitude;
        ny /= magnitude;
        magnitude = 1.0;
    }
    return StickVector{nx, ny, magnitude};
}

std::uint16_t TouchpadStickMapper::travelCoordinate(
    std::uint16_t anchor, double travel, double unit) noexcept {
    const auto value = static_cast<long>(
        std::lround(static_cast<double>(anchor) + travel * unit));
    return static_cast<std::uint16_t>(
        std::clamp(value, 0L, static_cast<long>(kTouchpadWidth - 1)));
}


TouchpadStickMapper::PinchPoint TouchpadStickMapper::pinchInAnchor(
    const StickVector& stick) noexcept {
    if (stick.magnitude <= 1e-9) return {static_cast<double>(kCenterX), static_cast<double>(kCenterY)};
    // Stick: x right positive, y up positive. Touchpad Y grows downwards, so
    // the finger's travel direction in touch space is (ux, -uy). The contact
    // starts on the outer edge opposite that direction: (sx, sy) = (-ux, +uy).
    const double ux = stick.x / stick.magnitude;
    const double uy = stick.y / stick.magnitude;
    const double sx = -ux;
    const double sy = uy;
    const double kInf = 1e30;
    double tx = kInf;
    double ty = kInf;
    if (sx > 1e-9) {
        tx = (static_cast<double>(kRightEdgeX) - kCenterX) / sx;
    } else if (sx < -1e-9) {
        tx = (static_cast<double>(kLeftEdgeX) - kCenterX) / sx;
    }
    if (sy > 1e-9) {
        ty = (static_cast<double>(kBottomEdgeY) - kCenterY) / sy;
    } else if (sy < -1e-9) {
        ty = (static_cast<double>(kTopEdgeY) - kCenterY) / sy;
    }
    const double t = (std::min)(tx, ty);
    if (t >= kInf) {
        return {static_cast<double>(kCenterX), static_cast<double>(kCenterY)};
    }
    return {static_cast<double>(kCenterX) + sx * t,
            static_cast<double>(kCenterY) + sy * t};
}

double TouchpadStickMapper::pinchInProgress(const StickVector& stick) noexcept {
    // The first report is anchored exactly at the boundary; from the next
    // report on the contact approaches the centre as the stick deflection grows
    // from the engage deadzone to full travel.
    return std::clamp((stick.magnitude - kEngageDeadzone) / (1.0 - kEngageDeadzone),
                      0.0, 1.0);
}

bool TouchpadStickMapper::updateTouch(TouchState& touch,
                                      const StickVector& stick,
                                      bool clickHeld,
                                      std::uint16_t anchorX,
                                      std::uint16_t anchorY,
                                      std::uint16_t travelX,
                                      std::uint16_t travelY,
                                      bool& activation) noexcept {
    activation = false;
    const double magnitude = stick.magnitude;

    // The stick has come back to the centre: a new outward stroke may start.
    if (touch.recenterRequired && magnitude <= kRecenterDeadzone) {
        touch.recenterRequired = false;
    }

    if (touch.active) {
        if (magnitude < kReleaseDeadzone) {
            // Centred: a held stick click keeps its anchor contact alive,
            // otherwise the finger is lifted.
            if (clickHeld) {
                touch.justActivated = false;
                touch.peakMagnitude = 0.0;
                touch.x = anchorX;
                touch.y = anchorY;
                return true;
            }
            touch = TouchState{};
            return false;
        }

        // Outward-only stroke: any meaningful movement back toward the centre
        // lifts the finger at once (no inward drag). The stick must reach the
        // centre again before another touch can start.
        if (touch.peakMagnitude > 0.0 &&
            magnitude <= touch.peakMagnitude - kInwardReleaseDelta) {
            const bool nearCentre = magnitude <= kRecenterDeadzone;
            touch = TouchState{};
            touch.recenterRequired = !nearCentre;
            return false;
        }

        if (touch.justActivated) {
            // The first report places the finger at the anchor. The next bridge
            // loop iteration (a few ms later) moves it towards the stick, so games
            // observe a touch-down followed by a clean directional swipe.
            touch.justActivated = false;
        }
        if (magnitude > touch.peakMagnitude) touch.peakMagnitude = magnitude;
        const double factor = std::clamp(
            (magnitude - kReleaseDeadzone) / (1.0 - kReleaseDeadzone),
            0.0, 1.0);
        const double unitX = stick.x / magnitude;
        const double unitY = stick.y / magnitude;
        touch.x = travelCoordinate(anchorX, static_cast<double>(travelX),
                                   unitX * factor);
        // DualSense touch Y grows downwards; stick Y is positive upwards.
        const auto y = static_cast<long>(std::lround(
            static_cast<double>(anchorY) - static_cast<double>(travelY) * unitY * factor));
        touch.y = static_cast<std::uint16_t>(
            std::clamp(y, 0L, static_cast<long>(kTouchpadHeight - 1)));
        return true;
    }

    // Not active. While a recenter is required, neither stick motion nor a
    // stick click (with the stick still deflected) may place a finger.
    if (touch.recenterRequired && magnitude > kRecenterDeadzone) {
        return false;
    }

    if (clickHeld) {
        // A stick click without deflection presses the touchpad at its anchor
        // and holding it keeps that contact alive.
        touch = TouchState{};
        touch.active = true;
        touch.justActivated = true;
        touch.x = anchorX;
        touch.y = anchorY;
        touch.peakMagnitude = magnitude;
        activation = true;
        return true;
    }

    if (magnitude < kEngageDeadzone) return false;

    // Fresh outward stroke: touch-down at the anchor; following reports follow
    // the stick outward until it starts returning to the centre.
    touch = TouchState{};
    touch.active = true;
    touch.justActivated = true;
    touch.x = anchorX;
    touch.y = anchorY;
    touch.peakMagnitude = magnitude;
    activation = true;
    return true;
}

bool TouchpadStickMapper::writeState(DualSenseInputState& state,
                                     bool touch1Active,
                                     std::uint16_t touch1X,
                                     std::uint16_t touch1Y,
                                     bool touch2Active,
                                     std::uint16_t touch2X,
                                     std::uint16_t touch2Y) noexcept {
    const bool changed =
        state.touch1Active != touch1Active || state.touch1X != touch1X ||
        state.touch1Y != touch1Y || state.touch2Active != touch2Active ||
        state.touch2X != touch2X || state.touch2Y != touch2Y;
    state.touch1Active = touch1Active;
    state.touch1X = touch1X;
    state.touch1Y = touch1Y;
    state.touch2Active = touch2Active;
    state.touch2X = touch2X;
    state.touch2Y = touch2Y;
    applying_ = touch1Active || touch2Active;
    return changed;
}

bool TouchpadStickMapper::clearTouches(DualSenseInputState& state) noexcept {
    leftTouch_ = TouchState{};
    rightTouch_ = TouchState{};
    pinchInPair_ = false;
    if (!applying_) return false;
    const bool changed = state.touch1Active || state.touch2Active;
    state.touch1Active = false;
    state.touch2Active = false;
    applying_ = false;
    return changed;
}

bool TouchpadStickMapper::apply(DualSenseInputState& state,
                                bool modifierHeld) noexcept {
    const bool rawModifier = modifierHeld;
    if (mode_ == TouchpadStickMode::Off) {
        modifierPressedPrev_ = rawModifier;
        toggleArmed_ = false;
        modifierHeld_ = false;
        clickHeldPrev_ = false;
        return clearTouches(state);
    }

    bool modifierActive = rawModifier;
    if (activation_ == TouchpadStickActivation::Toggle) {
        // A fresh press toggles the armed state; holding the button does not
        // auto-repeat. Releasing the button leaves the touchpad armed.
        if (rawModifier && !modifierPressedPrev_) toggleArmed_ = !toggleArmed_;
        modifierPressedPrev_ = rawModifier;
        modifierActive = toggleArmed_;
    } else {
        modifierPressedPrev_ = rawModifier;
        toggleArmed_ = false;
        modifierActive = rawModifier;
    }
    modifierHeld_ = modifierActive;
    if (!modifierActive) {
        clickHeldPrev_ = false;
        return clearTouches(state);
    }

    const bool leftClick = (state.buttons & button::kL3) != 0;
    const bool rightClick = (state.buttons & button::kR3) != 0;
    const bool clickHeld = leftClick || rightClick;
    const auto buttonsBefore = state.buttons;
    if (clickHeld) {
        if (!clickHeldPrev_) ++stats_.touchpadClicks;
        clickHeldPrev_ = true;
        // Pressing either stick while the touchpad modifier is held also
        // presses the virtual DualSense touchpad.
        state.buttons |= button::kTouchpadClick;
    } else {
        clickHeldPrev_ = false;
    }

    const StickVector left =
        readStick(state.lx, state.ly);
    const StickVector right =
        readStick(state.rx, state.ry);

    if (mode_ == TouchpadStickMode::Center) {
        // Center: both sticks are independent touch points anchored at the
        // centre and can be used simultaneously. Left stick owns touch 1 and
        // right stick owns touch 2, each over the whole pad.
        //
        // Inward pinch (zoom out): when both sticks are pushed toward each
        // other (left stick right, right stick left), the two contacts start
        // at the outer edges and converge to the centre as the sticks converge.
        const bool bothInward =
            left.magnitude >= kEngageDeadzone && right.magnitude >= kEngageDeadzone &&
            left.x >= kPinchInAxisMin && right.x <= -kPinchInAxisMin;
        if (pinchInPair_ || bothInward) {
            if (!pinchInPair_) {
                // A stick that was returning from an earlier stroke must be
                // centred again before it can join a new touch; clear its
                // recenter gate only once it has actually reached the centre.
                if (leftTouch_.recenterRequired && left.magnitude <= kRecenterDeadzone) {
                    leftTouch_.recenterRequired = false;
                }
                if (rightTouch_.recenterRequired && right.magnitude <= kRecenterDeadzone) {
                    rightTouch_.recenterRequired = false;
                }
                if (!leftTouch_.recenterRequired && !rightTouch_.recenterRequired) {
                    // Start (or restart) the paired pinch with both fingers at
                    // the outer edges. A single-stick contact that happened to
                    // be active before the second stick joined is replaced by
                    // the two-finger pinch.
                    const PinchPoint leftAnchor = pinchInAnchor(left);
                    const PinchPoint rightAnchor = pinchInAnchor(right);
                    leftTouch_ = TouchState{};
                    rightTouch_ = TouchState{};
                    leftTouch_.active = true;
                    leftTouch_.justActivated = true;
                    leftTouch_.x = static_cast<std::uint16_t>(std::lround(leftAnchor.x));
                    leftTouch_.y = static_cast<std::uint16_t>(std::lround(leftAnchor.y));
                    leftTouch_.peakMagnitude = left.magnitude;
                    rightTouch_.active = true;
                    rightTouch_.justActivated = true;
                    rightTouch_.x = static_cast<std::uint16_t>(std::lround(rightAnchor.x));
                    rightTouch_.y = static_cast<std::uint16_t>(std::lround(rightAnchor.y));
                    rightTouch_.peakMagnitude = right.magnitude;
                    pinchInPair_ = true;
                    ++stats_.touch1Activations;
                    ++stats_.touch2Activations;
                    ++stats_.activeReports;
                    const bool changed = writeState(
                        state, true, leftTouch_.x, leftTouch_.y,
                        true, rightTouch_.x, rightTouch_.y);
                    return changed || state.buttons != buttonsBefore;
                }
                // Still waiting for a returning stick to re-centre: fall
                // through to the normal per-stick update, whose recenter gates
                // keep the contacts inactive.
            } else {
                const bool leftReturning =
                    leftTouch_.peakMagnitude > 0.0 &&
                    left.magnitude <= leftTouch_.peakMagnitude - kInwardReleaseDelta;
                const bool rightReturning =
                    rightTouch_.peakMagnitude > 0.0 &&
                    right.magnitude <= rightTouch_.peakMagnitude - kInwardReleaseDelta;
                const bool leftStillPinching =
                    left.magnitude >= kReleaseDeadzone &&
                    left.x >= kPinchInAxisMin && !leftReturning;
                const bool rightStillPinching =
                    right.magnitude >= kReleaseDeadzone &&
                    right.x <= -kPinchInAxisMin && !rightReturning;
                if (!leftStillPinching || !rightStillPinching) {
                    // A pinch needs both fingers: the moment either stick
                    // starts returning toward neutral, stops pointing at the
                    // other stick, or is released, lift both contacts. Each
                    // stick that is not centred must then return to the centre
                    // before another stroke (outward or inward) can start.
                    const bool leftNeedsRecenter = left.magnitude > kRecenterDeadzone;
                    const bool rightNeedsRecenter = right.magnitude > kRecenterDeadzone;
                    leftTouch_ = TouchState{};
                    rightTouch_ = TouchState{};
                    leftTouch_.recenterRequired = leftNeedsRecenter;
                    rightTouch_.recenterRequired = rightNeedsRecenter;
                    pinchInPair_ = false;
                    const bool changed = writeState(state, false, 0, 0, false, 0, 0);
                    return changed || state.buttons != buttonsBefore;
                }
                if (left.magnitude > leftTouch_.peakMagnitude) {
                    leftTouch_.peakMagnitude = left.magnitude;
                }
                if (right.magnitude > rightTouch_.peakMagnitude) {
                    rightTouch_.peakMagnitude = right.magnitude;
                }
                leftTouch_.justActivated = false;
                rightTouch_.justActivated = false;
                leftTouch_.active = true;
                rightTouch_.active = true;
                // Each contact moves from its own boundary anchor straight to
                // the centre along its stick's angle; the progress is shared by
                // both contacts via their respective deflection magnitudes.
                const PinchPoint leftAnchor = pinchInAnchor(left);
                const PinchPoint rightAnchor = pinchInAnchor(right);
                const double leftProgress = pinchInProgress(left);
                const double rightProgress = pinchInProgress(right);
                leftTouch_.x = static_cast<std::uint16_t>(std::lround(
                    leftAnchor.x + (static_cast<double>(kCenterX) - leftAnchor.x) * leftProgress));
                leftTouch_.y = static_cast<std::uint16_t>(std::lround(
                    leftAnchor.y + (static_cast<double>(kCenterY) - leftAnchor.y) * leftProgress));
                rightTouch_.x = static_cast<std::uint16_t>(std::lround(
                    rightAnchor.x + (static_cast<double>(kCenterX) - rightAnchor.x) * rightProgress));
                rightTouch_.y = static_cast<std::uint16_t>(std::lround(
                    rightAnchor.y + (static_cast<double>(kCenterY) - rightAnchor.y) * rightProgress));
                ++stats_.activeReports;
                const bool changed = writeState(
                    state, true, leftTouch_.x, leftTouch_.y,
                    true, rightTouch_.x, rightTouch_.y);
                return changed || state.buttons != buttonsBefore;
            }
        }
        const bool wasLeftActive = leftTouch_.active;
        const bool wasRightActive = rightTouch_.active;
        bool leftActivation = false;
        bool rightActivation = false;
        updateTouch(leftTouch_, left, leftClick, kCenterX, kCenterY,
                    kCenterTravelX, kCenterTravelY, leftActivation);
        updateTouch(rightTouch_, right, rightClick, kCenterX, kCenterY,
                    kCenterTravelX, kCenterTravelY, rightActivation);
        if (leftActivation) ++stats_.touch1Activations;
        if (rightActivation) ++stats_.touch2Activations;
        if (!leftTouch_.active && !rightTouch_.active &&
            !wasLeftActive && !wasRightActive && !applying_) {
            return false;
        }
        if (!leftTouch_.active && !rightTouch_.active) {
            // Both sticks have been lifted (inward return or release). Keep the
            // per-stick recenter flags intact so a new touch requires centre.
            const bool changed = writeState(state, false, 0, 0, false, 0, 0);
            return changed || state.buttons != buttonsBefore;
        }
        ++stats_.activeReports;
        const bool changed = writeState(
            state, leftTouch_.active, leftTouch_.x, leftTouch_.y,
            rightTouch_.active, rightTouch_.x, rightTouch_.y);
        return changed || state.buttons != buttonsBefore;
    }

    // Split: each stick owns its own touch point and half of the touchpad.
    const bool wasLeftActive = leftTouch_.active;
    const bool wasRightActive = rightTouch_.active;
    bool leftActivation = false;
    bool rightActivation = false;
    updateTouch(leftTouch_, left, leftClick, kLeftSideCenterX, kCenterY,
                kSideTravelX, kSideTravelY, leftActivation);
    updateTouch(rightTouch_, right, rightClick, kRightSideCenterX, kCenterY,
                kSideTravelX, kSideTravelY, rightActivation);
    if (leftActivation) ++stats_.touch1Activations;
    if (rightActivation) ++stats_.touch2Activations;
    if (!leftTouch_.active && !rightTouch_.active &&
        !wasLeftActive && !wasRightActive && !applying_) {
        return false;
    }
    if (!leftTouch_.active && !rightTouch_.active) {
        const bool changed = writeState(state, false, 0, 0, false, 0, 0);
        return changed || state.buttons != buttonsBefore;
    }
    ++stats_.activeReports;
    const bool changed = writeState(
        state, leftTouch_.active, leftTouch_.x, leftTouch_.y,
        rightTouch_.active, rightTouch_.x, rightTouch_.y);
    return changed || state.buttons != buttonsBefore;
}

} // namespace asb::dualsense
