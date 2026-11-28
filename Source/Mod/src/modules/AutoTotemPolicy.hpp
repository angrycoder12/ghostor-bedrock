#pragma once
#include <cstdint>

namespace utility::modules::autototem {
enum class Screen { gameplay, inventory, other };
enum class Offhand { unknown, empty, totem, occupied };
enum class Action { none, open_inventory, move_cursor, shift_click, close_inventory };
struct Observation {
    bool verified{}, focused{}, alive{}, user_interrupted{};
    Screen screen{Screen::other};
    Offhand offhand{Offhand::unknown};
    int totem_slot{-1}; // 0..35; only a positively identified totem qualifies.
    int x{}, y{}; // Verified screen coordinates of that slot's center.
    bool coordinates_valid{}, cursor_at_slot{};
    std::uint64_t session{}, layout{};
};
struct Command { Action action{Action::none}; int x{}, y{}; };
// One command per observation. Caller acknowledges successful input dispatch;
// only subsequent observations establish inventory/equipment changes.
class Controller {
public:
    void reset() noexcept { phase_=Phase::idle; pending_=Action::none; }
    void acknowledge(bool success) noexcept { if(!success) phase_=Phase::blocked; pending_=Action::none; }
    Command tick(const Observation& o, std::uint64_t now) noexcept {
        if(!o.verified || !o.focused || !o.alive || o.user_interrupted) {
            phase_=Phase::blocked; pending_=Action::none; return {};
        }
        if(phase_==Phase::blocked || pending_!=Action::none) return {};
        if(phase_!=Phase::idle && (o.session!=session_ || now<started_ || now-started_>2500)) {
            phase_=Phase::blocked; return {};
        }
        switch(phase_) {
        case Phase::idle:
            if(o.screen!=Screen::gameplay || o.offhand!=Offhand::empty) return {};
            session_=o.session; started_=now; phase_=Phase::opening;
            return issue(Action::open_inventory);
        case Phase::opening:
            if(o.screen==Screen::gameplay) return {};
            if(o.screen!=Screen::inventory) break;
            if(o.offhand!=Offhand::empty || o.totem_slot<0 || o.totem_slot>=36) {
                phase_=Phase::closing; return issue(Action::close_inventory);
            }
            if(!o.coordinates_valid) break;
            slot_=o.totem_slot; layout_=o.layout; x_=o.x; y_=o.y;
            phase_=Phase::moving; return issue(Action::move_cursor,x_,y_);
        case Phase::moving:
            if(o.screen!=Screen::inventory || o.offhand!=Offhand::empty ||
               o.totem_slot!=slot_ || !o.coordinates_valid || o.layout!=layout_ || o.x!=x_ || o.y!=y_) break;
            if(!o.cursor_at_slot) return {};
            phase_=Phase::equipping; return issue(Action::shift_click,x_,y_);
        case Phase::equipping:
            if(o.screen!=Screen::inventory) break;
            if(o.offhand==Offhand::empty) return {}; // No repeated clicks if transfer fails.
            if(o.offhand!=Offhand::totem) break;
            phase_=Phase::closing; return issue(Action::close_inventory);
        case Phase::closing:
            if(o.screen==Screen::inventory) return {};
            if(o.screen==Screen::gameplay) { phase_=Phase::blocked; return {}; }
            break;
        case Phase::blocked: return {};
        }
        phase_=Phase::blocked; return {};
    }
    bool finished() const noexcept { return phase_==Phase::blocked; }
private:
    enum class Phase { idle, opening, moving, equipping, closing, blocked };
    Command issue(Action a,int x=0,int y=0) noexcept {pending_=a;return {a,x,y};}
    Phase phase_{Phase::idle}; Action pending_{Action::none};
    std::uint64_t started_{},session_{},layout_{};
    int slot_{-1},x_{},y_{};
};
}
