#include "../src/modules/AutoTotemModule.hpp"
#include <cassert>
using namespace utility::modules;
using namespace utility::modules::autototem;
Observation world() { return {true,true,true,false,Screen::gameplay,Offhand::empty,-1,0,0,false,false,1,1}; }
Command step(Controller& c,Observation o,unsigned t) { auto a=c.tick(o,t);c.acknowledge(true);return a; }
int main() {
    AutoTotemModule module;
    assert(!module.available()); module.set_enabled(true); assert(!module.enabled());
    Controller c; auto o=world();
    assert(step(c,o,0).action==Action::open_inventory);
    assert(step(c,o,10).action==Action::none);
    o.screen=Screen::inventory;o.totem_slot=12;o.coordinates_valid=true;o.x=123;o.y=456;
    auto command=step(c,o,100);assert(command.action==Action::move_cursor && command.x==123 && command.y==456);
    assert(step(c,o,150).action==Action::none);
    o.cursor_at_slot=true; assert(step(c,o,200).action==Action::shift_click);
    assert(step(c,o,300).action==Action::none);
    o.offhand=Offhand::totem;assert(step(c,o,400).action==Action::close_inventory);
    o.screen=Screen::gameplay;assert(step(c,o,500).action==Action::none);assert(c.finished());
    for(auto state:{Offhand::unknown,Offhand::occupied,Offhand::totem}) {
        c.reset();o=world();o.offhand=state;assert(step(c,o,0).action==Action::none);
    }
    c.reset();o=world();o.screen=Screen::inventory;assert(step(c,o,0).action==Action::none);
    c.reset();o=world();step(c,o,0);o.screen=Screen::inventory;
    assert(step(c,o,100).action==Action::close_inventory); // No totem.
    c.reset();o=world();step(c,o,0);assert(step(c,o,2501).action==Action::none);assert(c.finished());
    for(int failure=0;failure<7;++failure) {
        c.reset();o=world();step(c,o,0);o.screen=Screen::inventory;o.totem_slot=1;o.coordinates_valid=true;step(c,o,10);
        o.cursor_at_slot=true;
        switch(failure){case 0:o.focused=false;break;case 1:o.alive=false;break;case 2:o.user_interrupted=true;break;
          case 3:++o.session;break;case 4:++o.layout;break;case 5:o.totem_slot=2;break;case 6:o.offhand=Offhand::occupied;break;}
        assert(step(c,o,20).action==Action::none);assert(c.finished());
    }
    c.reset();o=world();assert(c.tick(o,0).action==Action::open_inventory);
    assert(c.tick(o,1).action==Action::none);c.acknowledge(false);assert(c.finished());
}
