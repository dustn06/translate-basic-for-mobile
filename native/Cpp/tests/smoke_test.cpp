#include "text_tools.hpp"

#include <cassert>

int main()
{
    assert(tb::trim_ascii("  hello\t") == "hello");
    assert(tb::trim_ascii("\n\r") == "");
    assert(tb::trim_ascii("already-trimmed") == "already-trimmed");
    return 0;
}
