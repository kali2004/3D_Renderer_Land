#version 330 core                      // verze, muze byt vyssi

layout(location = 0) in vec3 position; 
layout(location = 1) in vec3 normal;

out vec3 vNormal;
out vec3 fragmentWorld;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;
uniform float time;



void main() {
    vec3 pos = position;
    gl_Position = projection * view * model * vec4(pos, 1.0);
    fragmentWorld = (model * vec4(pos, 1.0)).xyz;
    vNormal = mat3(transpose(inverse(model))) * normal;
}