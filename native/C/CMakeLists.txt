add_library(tb_c_text STATIC src/tb_text.c)
target_include_directories(tb_c_text PUBLIC ${CMAKE_CURRENT_SOURCE_DIR}/include)
target_compile_features(tb_c_text PUBLIC c_std_99)
