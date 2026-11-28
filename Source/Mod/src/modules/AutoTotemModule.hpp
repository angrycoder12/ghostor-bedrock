#pragma once
#include "../framework/Module.hpp"
#include "AutoTotemPolicy.hpp"

namespace utility::modules {
// A native adapter must verify offhand contents, inventory screen identity,
// slot coordinates, focus/session and shift-click routing for the actual build.
// No such adapter exists in upstream. Do not substitute guessed memory offsets.
class AutoTotemPort {
public:
    virtual ~AutoTotemPort() = default;
    virtual bool verified() const noexcept = 0;
    virtual autototem::Observation observe() noexcept = 0;
    virtual std::uint64_t now_ms() const noexcept = 0;
    // Input dispatch must recheck focus and release all synthesized keys/buttons,
    // including on a partial SendInput failure. Never leave Shift held.
    virtual bool dispatch(autototem::Command) noexcept = 0;
    virtual void release() noexcept = 0;
};
class AutoTotemModule final : public Module {
public:
    explicit AutoTotemModule(AutoTotemPort* port=nullptr) noexcept : port_(port) {}
    std::string_view name() const noexcept override { return "AutoTotem"; }
    ModuleCategory category() const noexcept override { return ModuleCategory::combat; }
    bool available() const noexcept override { return port_ && port_->verified(); }
    void on_enable() override { controller_.reset(); }
    void on_disable() override { if(port_)port_->release(); controller_.reset(); }
    void on_tick() noexcept override {
        if(!available()) { if(port_)port_->release(); return; }
        const auto observation=port_->observe();
        // Rearm only after the previous inventory operation has ended and
        // gameplay is positively observed again. No retry loop on failed clicks.
        if(controller_.finished()) {
            if(observation.verified && observation.focused && observation.alive &&
               !observation.user_interrupted && observation.screen==autototem::Screen::gameplay &&
               observation.offhand==autototem::Offhand::totem) controller_.reset();
            return;
        }
        const auto command=controller_.tick(observation,port_->now_ms());
        if(command.action!=autototem::Action::none) controller_.acknowledge(port_->dispatch(command));
        if(controller_.finished()) port_->release();
    }
    std::vector<std::string> command_help() const override {
        return {"AutoTotem: unavailable until native offhand, inventory UI and shift-click routing are verified."};
    }
private:
    AutoTotemPort* port_{};
    autototem::Controller controller_;
};
}
