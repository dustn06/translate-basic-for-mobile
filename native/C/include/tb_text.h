#ifndef TB_TEXT_H
#define TB_TEXT_H

#include <stddef.h>

#ifdef __cplusplus
extern "C" {
#endif

/*
 * Copies source into destination while removing ASCII whitespace at both ends.
 * Returns 0 on success, -1 for invalid arguments, or -2 if capacity is too small.
 */
int tb_trim_ascii(const char *source, char *destination, size_t capacity);

#ifdef __cplusplus
}
#endif

#endif
