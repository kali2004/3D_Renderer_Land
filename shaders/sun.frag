#version 330 core

// Tyto vstupy z basic.vert musíme přijmout, i když je nepoužijeme,
// aby se propojily správně s Vertex shaderem.
in vec3 vNormal;  
in vec3 fragmentWorld;               
in float localY; 

out vec4 outColor;      

// Jediné, co nás zajímá, je barva slunce
uniform vec3 sunColor;

void main() {
    // Žádný Lambert, žádný Phong. Čistá zářivá barva.
    outColor = vec4(sunColor, 1.0);
}