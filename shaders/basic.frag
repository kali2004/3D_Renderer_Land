#version 330 core

in vec3 vNormal;  
in vec3 fragmentWorld;
out vec4 outColor;

uniform vec4 lightPosWorld;
uniform vec3 lightColor;
uniform float lightIntensity;

uniform vec4 moonPosWorld;
uniform vec3 moonColor;
uniform float moonIntensity;

uniform vec3 cameraPosWorld;

uniform vec3 objectColor;

void main() {
    vec3 lightDir = normalize(lightPosWorld.xyz - fragmentWorld);

    float NdotL = max(dot(vNormal, lightDir),0.0);

    vec3 specular = vec3(0.0);
    if (NdotL > 0.0) {
        vec3 reflectDir = reflect(-lightDir, vNormal);
        vec3 viewDir = normalize(cameraPosWorld - fragmentWorld);
        float spec = pow(max(dot(reflectDir, viewDir), 0.0), 5.0);
        specular = lightColor * spec * lightIntensity;
    }


   
    vec3 moonDir = normalize(moonPosWorld.xyz - fragmentWorld);

    float NdotL2 = max(dot(vNormal, moonDir),0.0);

    vec3 specular2 = vec3(0.0);
    if (NdotL2 > 0.0) {
        vec3 reflectDir2 = reflect(-moonDir, vNormal);
        vec3 viewDir2 = normalize(cameraPosWorld - fragmentWorld);
        float spec2 = pow(max(dot(reflectDir2, viewDir2), 0.0), 5.0);
        specular2 = moonColor * spec2 * moonIntensity;
    }
    vec4 moonvec4 = vec4(moonColor * moonIntensity * NdotL2,1.0); 

    vec3 ambient = vec3(0.1, 0.1, 0.1);
    
    outColor = (vec4(lightColor * lightIntensity * NdotL,1.0) + moonvec4 + vec4(specular,0.0) + vec4(specular2,0.0) + vec4(ambient, 1.0)) * vec4(objectColor, 1.0);
}
