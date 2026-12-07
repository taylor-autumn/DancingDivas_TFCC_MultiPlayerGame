Shader "Custom/whiteShader"
{
    Properties
    {
        //stuff that shows in the inspector

        //FOR THIS EXAMPLE DONT NEED BASE COLOR
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1) //rgba color, 1,1,1,1 = fully white and visible/opaque
        
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {} //2d is a texture, this line means there is no texture just make it white
    }

    SubShader //this is the actual shader
    {
        //meta data for the shader
        //TRANSPARENT FOR ALPHA

        //queue
        //if we want to render transparent objs, we want to render them last because iit's goingn to affect
        //what we paint
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        //the way it should be blended for transparent
        Blend SrcAlpha OneMinusSrcAlpha

        //CAN do multiple passes,
        //a pass is like steps that we do 

        //ex ps shader:
        //1 pass: do coloring
        //2 pass: pixelize everything
        //this is 2 passes
        //the more passes the more expensive a shader is

        Pass
        {
            //its a kind of language
            HLSLPROGRAM

            //vertex pass that may change vertices
            //vertex function is called vert, u can change it if you like
            #pragma vertex vert
            //ex: lugigi's mansion sucks up the ghosts, change the vertices on the model'
            //morphing vertices
            //fragment function is called frag
            #pragma fragment frag
            //changing pixels/painting.

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target //this runs for EVERY pixel on the obj, everything u write should be about that CURRENT PIXEL
            {
                //to make it flash


                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                //for this pixel, look at the textre/basemap, that is the SAMPLE_TEXTURE2D
                //based on where we curreclty are, the UV position (In.uv),
                //look at the UV map, anf find the appropriate pixel on the texture
                //and then multiply by baseColor (tint) (NORMALLY, NOT FOR THIS EXAMPLE)
                //this pixel is THAT COLOR

                //for this
                color.rgb=_BaseColor.rgb; //change color to white (or whatever base color is) but LEAVE alpha 

                return color;

                ///all this does is spit out the texture
            }
            ENDHLSL
        }
    }
}
