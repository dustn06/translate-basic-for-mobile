add_library(tb_cpp_text STATIC src/text_tools.cpp)
target_include_directories(tb_cpp_text PUBLIC ${CMAKE_CURRENT_SOURCE_DIR}/include)
target_compile_features(tb_cpp_text PUBLIC cxx_std_17)
target_link_libraries(tb_cpp_text PUBLIC tb_c_text)

add_executable(tb_native_smoke_test tests/smoke_test.cpp)
target_link_libraries(tb_native_smoke_test PRIVATE tb_cpp_text)
