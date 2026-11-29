#ifndef TB_TEXT_TOOLS_HPP
#define TB_TEXT_TOOLS_HPP

#include <string>

namespace tb {

// Trims ASCII whitespace at both ends. Throws std::runtime_error on native errors.
std::string trim_ascii(const std::string& value);

} // namespace tb

#endif
