#include "text_tools.hpp"
#include "tb_text.h"

#include <stdexcept>
#include <vector>

namespace tb {

std::string trim_ascii(const std::string& value)
{
    std::vector<char> buffer(value.size() + 1);
    const int status = tb_trim_ascii(value.c_str(), buffer.data(), buffer.size());
    if (status != 0) {
        throw std::runtime_error("C text trimming failed");
    }
    return std::string(buffer.data());
}

} // namespace tb
